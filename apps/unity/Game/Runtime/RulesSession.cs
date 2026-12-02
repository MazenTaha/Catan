using System;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json.Linq;

namespace Catnight
{
    // Local matches only. Full snapshots contain hidden hands and must never be broadcast.
    public sealed class RulesSession : IDisposable
    {
        [DllImport("CatnightRulesUnity", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr catnight_request(byte[] utf8);
        [DllImport("CatnightRulesUnity", CallingConvention = CallingConvention.Cdecl)]
        private static extern void catnight_free(IntPtr response);

        private long identifier;
        public JObject Snapshot { get; private set; }
        public JObject State => (JObject)Snapshot["state"];
        public int Actor => (int)Snapshot["actor"];
        public JArray Legal => (JArray)Snapshot["legal"];

        private static JObject Request(JObject request)
        {
            byte[] utf8 = Encoding.UTF8.GetBytes(request.ToString(Newtonsoft.Json.Formatting.None) + "\0");
            IntPtr pointer = catnight_request(utf8);
            if (pointer == IntPtr.Zero) throw new InvalidOperationException("The rules library could not allocate a response.");
            try
            {
                int length = 0;
                while (Marshal.ReadByte(pointer, length) != 0) length++;
                byte[] bytes = new byte[length];
                Marshal.Copy(pointer, bytes, 0, length);
                return JObject.Parse(Encoding.UTF8.GetString(bytes));
            }
            finally { catnight_free(pointer); }
        }

        private static JObject RequireSuccess(JObject response)
        {
            if ((bool?)response["ok"] != true)
                throw new InvalidOperationException((string)response["error"]?["message"] ?? "The rules request failed.");
            return response;
        }

        private RulesSession(JObject response)
        {
            Snapshot = RequireSuccess(response);
            identifier = (long)response["session"];
        }

        public static RulesSession Create(JObject config) => new RulesSession(Request(new JObject { ["op"] = "create", ["config"] = config }));
        public static RulesSession Restore(JObject record) => new RulesSession(Request(new JObject { ["op"] = "restore", ["record"] = record }));
        public static JObject Topology() => RequireSuccess(Request(new JObject { ["op"] = "topology" }));

        private JObject Call(string operation, JToken action = null)
        {
            if (identifier == 0) throw new ObjectDisposedException(nameof(RulesSession));
            var request = new JObject { ["op"] = operation, ["session"] = identifier };
            if (action != null) request["action"] = action;
            return RequireSuccess(Request(request));
        }

        // A failed action throws without replacing the current snapshot or native state.
        public JObject Dispatch(JToken action)
        {
            Snapshot = Call("dispatch", action);
            return Snapshot;
        }

        public JToken Suggest() => Call("suggest")["action"];
        public JObject Record() => (JObject)Call("record")["record"];

        public void Dispose()
        {
            if (identifier == 0) return;
            Call("destroy");
            identifier = 0;
            Snapshot = null;
        }
    }
}
