// C ABI for Unity. The existing C++ rules stay the only native rules implementation.
// Each response is UTF-8 allocated by this DLL; callers release it with catnight_free.
#include <cstdlib>
#include <cstring>
#include <exception>
#include <map>
#include <mutex>
#include <string>

#include "CatnightRules/Bots.h"
#include "CatnightRules/Serialize.h"

#if defined(_WIN32)
#define BRIDGE_API extern "C" __declspec(dllexport)
#else
#define BRIDGE_API extern "C" __attribute__((visibility("default")))
#endif

namespace {
using namespace catnight;

struct Session {
  GameState state;
  Json actions = Json::Array();
};

std::mutex sessionsMutex;
std::map<int64_t, Session> sessions;
int64_t nextSession = 1;
constexpr size_t maxRequestBytes = 8 * 1024 * 1024;
constexpr size_t maxActions = 100000;

Json Error(const std::string& code, const std::string& message) {
  return Json::Object().Set("ok", false).Set("error", Json::Object().Set("code", code).Set("message", message));
}

Json BuildPrices() {
  const std::pair<const char*, CostKey> items[] = {
      {"BuildCauseway", CostKey::Causeway}, {"BuildOutpost", CostKey::Outpost},
      {"BuildCitadel", CostKey::Citadel}, {"BuyOmen", CostKey::Omen},
  };
  Json prices = Json::Object();
  for (const auto& [action, item] : items) {
    Json resources = Json::Object();
    for (Resource key : kResources) {
      int count = Cost(item).Get(key);
      if (count > 0) resources.Set(Name(key), count);
    }
    prices.Set(action, std::move(resources));
  }
  return prices;
}

Json Snapshot(int64_t id, const Session& session, Json events = Json::Array()) {
  const auto& state = session.state;
  Json legal = Json::Array();
  for (const auto& action : LegalActions(state)) legal.Push(ActionToJson(action));
  Json scores = Json::Array();
  Json bankRates = Json::Array();
  for (size_t p = 0; p < state.players.size(); p++) {
    scores.Push(VictoryPoints(state, static_cast<int>(p), state.phase.kind == PhaseKind::Ended));
    Json rates = Json::Array();
    for (int rate : BankRates(state, static_cast<int>(p))) rates.Push(rate);
    bankRates.Push(std::move(rates));
  }
  auto stateJson = StateToJson(state);
  const auto stateHash = GoldenHash(stateJson.Canonical());
  const auto eventHash = GoldenHash(events.Canonical());
  return Json::Object().Set("ok", true).Set("session", id).Set("state", std::move(stateJson))
      .Set("stateHash", stateHash).Set("eventHash", eventHash)
      .Set("actor", ActiveActor(state)).Set("scores", std::move(scores)).Set("bankRates", std::move(bankRates))
      .Set("buildPrices", BuildPrices())
      .Set("legal", std::move(legal)).Set("events", std::move(events));
}

Json TopologyJson() {
  const auto& topology = GetTopology();
  Json vertices = Json::Array();
  for (const auto& id : topology.vertexIds) vertices.Push(id);
  Json edges = Json::Array();
  for (const auto& id : topology.edgeIds) edges.Push(id);
  return Json::Object().Set("ok", true).Set("version", 1)
      .Set("vertices", std::move(vertices)).Set("edges", std::move(edges));
}

Json Request(const Json& request) {
  if (!request.IsObj()) return Error("BAD_REQUEST", "Expected a JSON object.");
  const Json* opValue = request.Get("op");
  if (!opValue || !opValue->IsStr()) return Error("BAD_REQUEST", "Missing operation.");
  const auto& op = opValue->AsStr();
  if (op == "topology") return TopologyJson();

  if (op == "create" || op == "restore") {
    if (sessions.size() >= 32) return Error("SESSION_LIMIT", "Close a match before opening another.");
    const Json* record = request.Get("record");
    const Json* config = request.Get("config");
    const Json* actions = nullptr;
    if (op == "restore") {
      if (!record || !record->IsObj()) return Error("BAD_RECORD", "Missing game record.");
      const auto* format = record->Get("format");
      const auto* version = record->Get("version");
      if (!format || !format->IsStr() || format->AsStr() != "hexfall-record" ||
          !version || !version->IsInt() || version->AsInt() != 1)
        return Error("BAD_RECORD", "Unsupported game record.");
      config = record->Get("config");
      actions = record->Get("actions");
      if (!actions || !actions->IsArr() || actions->Items().size() > maxActions)
        return Error("BAD_RECORD", "Invalid action history.");
    }
    GameConfig parsed;
    std::string error;
    if (!config || !ConfigFromJson(*config, parsed, &error)) return Error("BAD_CONFIG", error);
    if (const auto invalid = ValidateConfig(parsed)) return Error("BAD_CONFIG", *invalid);
    Session session{CreateGame(parsed), Json::Array()};
    if (actions) {
      for (const auto& value : actions->Items()) {
        Action action;
        if (!ActionFromJson(value, action, &error)) return Error("BAD_RECORD", error);
        auto outcome = ApplyRecordedAction(session.state, action);
        if (!outcome.ok) return Error("BAD_RECORD", outcome.error.code + ": " + outcome.error.message);
        session.state = std::move(outcome.state);
        session.actions.Push(value);
      }
    }
    const int64_t id = nextSession++;
    auto response = Snapshot(id, session);
    sessions.emplace(id, std::move(session));
    return response;
  }

  const auto* idValue = request.Get("session");
  if (!idValue || !idValue->IsInt()) return Error("BAD_SESSION", "Missing match identifier.");
  const int64_t id = idValue->AsInt();
  auto found = sessions.find(id);
  if (found == sessions.end()) return Error("BAD_SESSION", "This match is no longer open.");
  auto& session = found->second;
  if (op == "destroy") {
    sessions.erase(found);
    return Json::Object().Set("ok", true);
  }
  if (op == "snapshot") return Snapshot(id, session);
  if (op == "record") {
    return Json::Object().Set("ok", true).Set("record", Json::Object()
        .Set("format", "hexfall-record").Set("version", 1)
        .Set("config", ConfigJson(session.state.config)).Set("actions", session.actions));
  }
  if (op == "suggest") {
    const auto action = DecideAction(session.state);
    return Json::Object().Set("ok", true).Set("action", action ? ActionToJson(*action) : Json());
  }
  if (op != "dispatch") return Error("BAD_OPERATION", "Unknown operation.");
  if (session.actions.Items().size() >= maxActions) return Error("ACTION_LIMIT", "Match history is full.");
  const auto* value = request.Get("action");
  Action action;
  std::string error;
  if (!value || !ActionFromJson(*value, action, &error)) return Error("BAD_ACTION", error);
  auto outcome = ApplyAction(session.state, action);
  if (!outcome.ok) return Error(outcome.error.code, outcome.error.message);
  // Build the response before replacing the current state, keeping rejected calls atomic.
  Session next{std::move(outcome.state), session.actions};
  next.actions.Push(ActionToJson(action));
  Json events = Json::Array();
  for (auto& event : outcome.events) events.Push(std::move(event));
  auto response = Snapshot(id, next, std::move(events));
  session = std::move(next);
  return response;
}

char* CopyResponse(const Json& response) {
  const auto text = response.Canonical();
  auto* buffer = static_cast<char*>(std::malloc(text.size() + 1));
  if (buffer) std::memcpy(buffer, text.c_str(), text.size() + 1);
  return buffer;
}
}  // namespace

BRIDGE_API char* catnight_request(const char* utf8) noexcept {
  try {
    if (!utf8) return CopyResponse(Error("BAD_REQUEST", "Missing request."));
    // Bounded scan prevents accidental unbounded managed string marshalling.
    size_t length = 0;
    while (length <= maxRequestBytes && utf8[length]) length++;
    if (length > maxRequestBytes) return CopyResponse(Error("BAD_REQUEST", "Request exceeds 8 MB."));
    std::string error;
    auto request = catnight::Json::Parse(std::string_view(utf8, length), &error);
    if (!error.empty()) return CopyResponse(Error("BAD_JSON", error));
    std::lock_guard<std::mutex> lock(sessionsMutex);
    return CopyResponse(Request(request));
  } catch (const std::exception& error) {
    try { return CopyResponse(Error("INTERNAL_ERROR", error.what())); } catch (...) { return nullptr; }
  } catch (...) {
    return nullptr;
  }
}

BRIDGE_API void catnight_free(void* buffer) noexcept { std::free(buffer); }
