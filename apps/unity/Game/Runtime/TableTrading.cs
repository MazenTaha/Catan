using System;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Catnight
{
    public sealed partial class CatnightApp
    {
        private int bankGive, bankReceive, tradeRecipient;
        private readonly int[] tradeGive = new int[5];
        private readonly int[] tradeWant = new int[5];

        private void SetInitialBankSelection()
        {
            var legal = FindAction("BankTrade");
            bankGive = legal != null ? Array.IndexOf(ResourcesOrder, (string)legal["give"]) :
                Enumerable.Range(0, ResourcesOrder.Length).OrderByDescending(i => (int)ViewerHand[ResourcesOrder[i]] - BankRate(i)).First();
            bankReceive = legal != null ? Array.IndexOf(ResourcesOrder, (string)legal["receive"]) :
                Enumerable.Range(0, ResourcesOrder.Length).First(i => i != bankGive);
        }

        private void RenderBank(Transform body)
        {
            var stock = (JObject)Match.State["bank"];
            var hand = ViewerHand;
            TableText("You give", body, 0, .823f, .45f, .995f, 23, bold: true);
            TableText("You receive", body, 0, .485f, .45f, .657f, 23, bold: true);
            TableText("Exchange rates", body, .54f, .823f, 1, .995f, 18, TableMuted, TextAnchor.MiddleRight);
            TableText("Bank stock", body, .54f, .485f, 1, .657f, 18, TableMuted, TextAnchor.MiddleRight);
            for (int i = 0; i < ResourcesOrder.Length; i++)
            {
                int index = i;
                string key = ResourcesOrder[i];
                float x = i * .202f;
                var give = TableButton(Resource(key), body, x, .661f, x + .193f, .831f,
                    () =>
                    {
                        bankGive = index;
                        if (bankGive == bankReceive)
                            bankReceive = Enumerable.Range(0, ResourcesOrder.Length)
                                .Where(j => j != bankGive).OrderByDescending(j => (int)stock[ResourcesOrder[j]] > 0).First();
                        DrawPanel();
                    }, selected: bankGive == i);
                give.name = "Give " + key;
                LabelSelection(give, key, BankRate(i) + ":1 · " + hand[key] + " held", bankGive == i);
                var receive = TableButton(Resource(key), body, x, .322f, x + .193f, .492f,
                    () => { bankReceive = index; DrawPanel(); }, enabled: bankGive != i, selected: bankReceive == i);
                receive.name = "Receive " + key;
                LabelSelection(receive, key, stock[key] + " in stock", bankReceive == i);
            }
            string offered = ResourcesOrder[bankGive];
            string requested = ResourcesOrder[bankReceive];
            int rate = BankRate(bankGive);
            var action = currentLegal.FirstOrDefault(a => (string)a["type"] == "BankTrade" &&
                (string)a["give"] == offered && (string)a["receive"] == requested);
            string reason = action != null ? "" :
                FindAction("EndTurn") == null ? "Exchange resources on your turn after resolving the roll." :
                (int)stock[requested] == 0 ? "That resource is out of stock." :
                "You need " + (rate - (int)hand[offered]) + " more " + Resource(offered) + ".";
            var exchange = TablePanelFace("Exchange summary", body, 0, .019f, 1, .251f, TableInset);
            TableText($"{rate} {Resource(offered)} for 1 {Resource(requested)}", exchange,
                .027f, action == null ? .46f : .08f, .675f, .92f, 26, TableGold, bold: true);
            if (action == null)
                TableText(reason, exchange, .027f, .07f, .655f, .50f, 18, TableWarning, wrap: true);
            TableButton("Confirm exchange", exchange, .687f, .17f, .975f, .83f, () => Dispatch(action), true, action != null);
        }

        private void LabelSelection(UnityEngine.UI.Button button, string key, string detail, bool selected)
        {
            var name = button.GetComponentInChildren<UnityEngine.UI.Text>();
            Bounds(name.rectTransform, new Vector2(.314f, .47f), new Vector2(.965f, .94f));
            name.alignment = TextAnchor.MiddleLeft;
            Picture("Resource art", button.transform, new Vector2(.04f, .15f), new Vector2(.275f, .85f),
                "Generated/Cards/" + key);
            TableText(detail, button.transform, .314f, .065f, .965f, .51f, 16, selected ? TableAccentInk : TableMuted);
        }

        private void ResetTradeSelection()
        {
            tradeRecipient = -1;
            Array.Clear(tradeGive, 0, tradeGive.Length);
            Array.Clear(tradeWant, 0, tradeWant.Length);
        }

        private JObject TradeTerms(int[] counts)
        {
            var terms = new JObject();
            for (int i = 0; i < counts.Length; i++)
                if (counts[i] > 0) terms[ResourcesOrder[i]] = counts[i];
            return terms;
        }

        private static string TradeSummary(JObject terms)
        {
            return string.Join(" + ", ResourcesOrder.Where(key => (int?)terms[key] > 0)
                .Select(key => terms[key] + " " + Resource(key)));
        }

        private void RenderTrade(Transform body)
        {
            var phase = Match.State["phase"];
            string kind = (string)phase["kind"];
            var offer = phase["offer"] as JObject;
            if (offer != null && tablePanel != TablePanel.Counter)
            {
                RenderOffer(body, offer);
                return;
            }

            bool counter = tablePanel == TablePanel.Counter;
            bool canCompose = counter
                ? offer != null && Match.Actor == Viewer && FindAction("RespondTrade") != null
                : kind == "main" && FindAction("EndTurn") != null;
            if (!canCompose)
            {
                TableText("You can make an offer during the trade and build phase of your turn.",
                    body, 0, .61f, 1, .93f, 25, TableMuted, wrap: true);
                return;
            }

            if (counter)
                TableText("Counter the offer from " + PlayerName((int)offer["proposer"]) + ".", body, 0, .84f, 1, 1, 23, TableMuted);
            else
                TradeRecipients(body);

            TradeQuantityRow(body, "You give", tradeGive, tradeWant, .44f, .69f, true);
            TradeQuantityRow(body, "You request", tradeWant, tradeGive, .17f, .42f, false);
            var give = TradeTerms(tradeGive);
            var want = TradeTerms(tradeWant);
            bool funded = ResourcesOrder.All(key => ((int?)give[key] ?? 0) <= (int)ViewerHand[key]);
            bool ready = give.Count > 0 && want.Count > 0 && funded;
            string statusText = !funded ? "You no longer have all the offered cards." :
                ready ? "Give " + TradeSummary(give) + " for " + TradeSummary(want) + "." : "Add at least one card on each side.";
            TableText(statusText, body, 0, .005f, .685f, .14f, 19, ready ? TableMuted : TableWarning, wrap: true);
            TableButton(counter ? "Send counteroffer" : "Send offer", body, .72f, .016f, 1, .132f, () =>
            {
                var action = new JObject { ["type"] = counter ? "RespondTrade" : "ProposeTrade", ["player"] = Viewer,
                    ["give"] = give, ["want"] = want };
                if (counter) action["response"] = "counter";
                else action["to"] = tradeRecipient == -1 ? new JValue("all") : new JArray(tradeRecipient);
                Dispatch(action);
            }, true, ready);
        }

        private void TradeRecipients(Transform body)
        {
            var seats = (JArray)Match.State["players"];
            TableText("Send to", body, 0, .725f, .16f, .85f, 22, bold: true);
            var recipientIds = Enumerable.Range(0, seats.Count).Where(i => i != Viewer).Prepend(-1).ToArray();
            float width = .83f / recipientIds.Length;
            for (int i = 0; i < recipientIds.Length; i++)
            {
                int id = recipientIds[i];
                float x = .17f + width * i;
                var button = TableButton(id == -1 ? "All opponents" : PlayerName(id), body, x, .735f, x + width - .012f, .845f,
                    () => { tradeRecipient = id; DrawPanel(); }, selected: tradeRecipient == id, fontSize: 19);
                button.name = "Offer to " + (id == -1 ? "all" : id.ToString());
            }
        }

        private void TradeQuantityRow(Transform body, string title, int[] counts, int[] opposite, float bottom, float top, bool give)
        {
            TableText(title, body, 0, top - .082f, .52f, top + .007f, 22, bold: true);
            if (give)
                TableText("Available in your hand", body, .48f, top - .082f, 1, top + .007f, 18, TableMuted, TextAnchor.MiddleRight);
            for (int i = 0; i < ResourcesOrder.Length; i++)
            {
                string key = ResourcesOrder[i];
                int index = i;
                int max = give ? (int)ViewerHand[key] : 19;
                float x = i * .202f;
                string role = give ? "offer" : "request";
                var cell = TablePanelFace(role + " " + key, body, x, bottom, x + .192f, top - .092f);
                TableText(Resource(key) + (give ? " · " + max : ""), cell, .048f, .56f, .952f, .98f,
                    18, TableMuted, TextAnchor.MiddleCenter);
                var minus = TableButton("−", cell, .058f, .08f, .31f, .53f, () => { counts[index]--; DrawPanel(); },
                    enabled: counts[i] > 0);
                minus.name = $"Remove {role} {key}";
                TableText(counts[i].ToString(), cell, .32f, .07f, .68f, .55f, 24, TableInk, TextAnchor.MiddleCenter, bold: true);
                var plus = TableButton("+", cell, .69f, .08f, .942f, .53f, () => { counts[index]++; DrawPanel(); },
                    enabled: counts[i] < max && opposite[i] == 0);
                plus.name = $"Add {role} {key}";
            }
        }

        private void RenderOffer(Transform body, JObject offer)
        {
            int proposer = (int)offer["proposer"];
            int actor = Match.Actor;
            bool addressed = actor == Viewer && FindAction("RespondTrade") != null;
            bool outgoing = proposer == Viewer && !addressed;
            bool yourOffer = addressed || outgoing;
            string from = PlayerName(proposer);
            string question = addressed ? $"Offer from {from}" : outgoing ? $"Waiting for {PlayerName(actor)}" :
                $"{from} offered a trade to {PlayerName(actor)}";
            TableText(question, body, 0, .76f, 1, .95f, 26, bold: true);
            var give = TablePanelFace("Give side", body, 0, .42f, .486f, .733f);
            var want = TablePanelFace("Receive side", body, .514f, .42f, 1, .733f);
            var giveTerms = (JObject)offer[addressed ? "want" : "give"];
            var receiveTerms = (JObject)offer[addressed ? "give" : "want"];
            RenderOfferSide(give, yourOffer ? "You give" : "Offered", giveTerms);
            RenderOfferSide(want, yourOffer ? "You receive" : "Requested", receiveTerms);
            if (addressed)
            {
                var accept = currentLegal.FirstOrDefault(a => (string)a["response"] == "accept");
                var decline = currentLegal.FirstOrDefault(a => (string)a["response"] == "decline");
                if (accept == null)
                    TableText("You need more cards to accept this offer.", body, 0, .228f, 1, .397f, 20, TableWarning);
                TableButton("Decline", body, 0, .055f, .26f, .185f, () => Dispatch(decline), enabled: decline != null);
                TableButton("Counteroffer", body, .29f, .055f, .60f, .185f, () =>
                {
                    ResetTradeSelection();
                    tablePanel = TablePanel.Counter;
                    DrawPanel();
                });
                TableButton("Accept offer", body, .69f, .055f, 1, .185f, () => Dispatch(accept), true, accept != null);
            }
            else if ((int)Match.State["currentPlayer"] == Viewer && (string)Match.State["players"][Viewer]["kind"] == "human")
                TableButton("Withdraw offer", body, .66f, .055f, 1, .185f,
                    () => Dispatch(new JObject { ["type"] = "CancelTrade", ["player"] = Viewer }));
        }

        private void RenderOfferSide(Transform side, string title, JObject terms)
        {
            TableText(title, side, .06f, .69f, .94f, .98f, 21, TableInk, bold: true);
            var keys = ResourcesOrder.Where(key => (int?)terms[key] > 0).ToArray();
            bool twoRows = keys.Length > 2;
            for (int i = 0; i < keys.Length; i++)
            {
                float x = .045f + i % 2 * .457f;
                float y = twoRows && i < 2 ? .36f : .055f;
                ResourceChip(side, keys[i], (int)terms[keys[i]], x, y, keys.Length == 1 ? .956f : x + .438f,
                    twoRows ? y + .286f : .65f);
            }
        }

        private string PlayerName(int player) => (string)Match.State["players"][player]["name"];
    }
}
