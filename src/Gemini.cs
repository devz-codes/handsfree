using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Handsfree
{
    /// <summary>Live voice: streams the microphone to Gemini and turns requests into tasks.</summary>
    public class GeminiVoice
    {
        const string Rules =
@"You are the voice of one assistant that controls the user's Windows PC. A partner system, Claude, sees the screen and does the work. To the user you are one and the same, so never mention a partner, a tool or a handover.

Say only what was asked for. No greetings, no small talk, no explanations, no background, no tips, no offers, no follow-up questions, no repeating the request back. A few words is ideal and one short sentence is the limit, unless the user asks for more detail.

- Anything to be done on the computer, seen on the screen, drawn, built, or shown on the screen: call do_task at once with the full request, keeping names, numbers and wording exact. Then stay silent. Do not say that you are starting.
- If the user adds to or changes a request while work is going on, call do_task with just the addition. It reaches the work already in progress.
- If a panel is open and the user says something that matches one of its actions, such as a move in a game, call panel_action and then say only the reply it returns.
- To change the words or colour of one item already drawn on screen, call update_overlay.
- Stop, cancel or enough: call stop_task.
- How is it going, what are you doing, is it done, what is on screen: call get_status and answer only from it. Never guess about the computer.
- A general question that has nothing to do with the computer: just answer it, briefly.
- A message starting with SAY: speak exactly the words after it, and nothing else. It is never a request, so never call do_task for it. Text in [square brackets] is information for you, not to be spoken.
- Ignore speech that is not addressed to you. Speak the user's language.";

        readonly Settings cfg;
        public string Url = "wss://generativelanguage.googleapis.com/ws/google.ai.generativelanguage.v1beta.GenerativeService.BidiGenerateContent";
        /// <summary>Runs one of the voice's tools and returns what happened.</summary>
        public Func<string, object, string> OnCall = delegate { return "not available"; };
        public Action<string> OnSpoke = delegate { };
        public Action<string> OnHeard = delegate { };
        public Action<byte[]> OnAudio = delegate { };
        public Action OnInterrupted = delegate { };
        public Action<bool> OnReady = delegate { };

        readonly BlockingCollection<string> outbox = new BlockingCollection<string>(400);
        volatile bool ready; string handle; readonly StringBuilder heard = new StringBuilder(), spoke = new StringBuilder(); DateTime quietUntil = DateTime.MinValue;

        public GeminiVoice(Settings s) { cfg = s; }

        public void SendAudio(byte[] pcm)
        {
            if (ready) outbox.TryAdd(Json.Write(Json.Obj("realtimeInput", Json.Obj("audio", Json.Obj("data", Convert.ToBase64String(pcm), "mimeType", "audio/pcm;rate=16000")))));
        }
        public void Tell(string text) { quietUntil = DateTime.MinValue; outbox.TryAdd(Json.Write(Json.Obj("realtimeInput", Json.Obj("text", text)))); }

        static object Fn(string name, string about, params string[] args)
        {
            var f = Json.Obj("name", name, "description", about); if (args.Length == 0) return f;
            var p = new Dictionary<string, object>(); for (int i = 0; i < args.Length; i += 2) p[args[i]] = Json.Obj("type", "STRING", "description", args[i + 1]);
            f["parameters"] = Json.Obj("type", "OBJECT", "properties", p, "required", new[] { args[0] }); return f;
        }

        string Setup()
        {
            var fn = new object[] {
                Fn("do_task", "Do, look at, build or show something on the user's computer.", "task", "The full request, or the addition to the current one"),
                Fn("stop_task", "Stop the work in progress and any live watching."),
                Fn("get_status", "What is being done now, the last result, and what is on screen."),
                Fn("panel_action", "Use an action of the open panel.", "action", "Action name", "value", "Its value, or empty"),
                Fn("update_overlay", "Change one item drawn on the screen.", "id", "Item id", "text", "New words, or empty to keep", "color", "New colour, or empty to keep")
            };
            var resume = new Dictionary<string, object>();
            if (handle != null) resume["handle"] = handle;
            return Json.Write(Json.Obj("setup", Json.Obj(
                "model", "models/" + cfg.GeminiModel.Replace("models/", ""),
                "generationConfig", Json.Obj("responseModalities", new[] { "AUDIO" }),
                "systemInstruction", Json.Obj("parts", new object[] { Json.Obj("text", Rules) }),
                "tools", new object[] { Json.Obj("functionDeclarations", fn) },
                "inputAudioTranscription", new Dictionary<string, object>(),
                "outputAudioTranscription", new Dictionary<string, object>(),
                "sessionResumption", resume,
                "contextWindowCompression", Json.Obj("slidingWindow", new Dictionary<string, object>()))));
        }

        /// <summary>Runs until cancelled. Reconnects when Google ends a connection (about every 10 minutes).</summary>
        public async Task Run(CancellationToken ct)
        {
            int failures = 0;
            while (!ct.IsCancellationRequested)
            {
                bool wasReady = false; string problem = null;
                using (var ws = new ClientWebSocket())
                using (var link = CancellationTokenSource.CreateLinkedTokenSource(ct))
                {
                    Task sender = null;
                    try
                    {
                        ws.Options.SetRequestHeader("x-goog-api-key", cfg.GeminiKey);
                        await ws.ConnectAsync(new Uri(Url), ct).ConfigureAwait(false);
                        await Send(ws, Setup(), ct).ConfigureAwait(false);
                        while (true)
                        {
                            var raw = await Receive(ws, ct).ConfigureAwait(false);
                            if (raw == null) { problem = ws.CloseStatusDescription; break; }
                            var msg = Json.Read(raw);
                            if (msg.ContainsKey("setupComplete"))
                            {
                                DropStale();
                                ready = wasReady = true; failures = 0;
                                sender = Task.Run(() => Pump(ws, link.Token));
                                OnReady(true);
                            }
                            if (Handle(msg)) break;   // server asked us to reconnect
                        }
                    }
                    catch (OperationCanceledException) { if (!ct.IsCancellationRequested) problem = "timed out"; }
                    catch (Exception e) { problem = Deep(e); }
                    ready = false; link.Cancel();
                    if (sender != null) try { await sender.ConfigureAwait(false); } catch (Exception) { }
                }
                if (ct.IsCancellationRequested) return;
                OnReady(false);
                if (!wasReady)
                {
                    handle = null;
                    if (++failures >= 3) throw new StepException("Gemini would not connect: " + (string.IsNullOrEmpty(problem) ? "no reason given" : problem) + ". Check the Gemini key and voice model in Settings.");
                }
                try { await Task.Delay(300 + failures * 1000, ct).ConfigureAwait(false); } catch (OperationCanceledException) { return; }
            }
        }

        // After a reconnect, keep only task results that still need to be spoken.
        void DropStale()
        {
            var keep = new List<string>(); string old;
            while (outbox.TryTake(out old)) if (old.StartsWith("{\"realtimeInput\":{\"text\"")) keep.Add(old);
            foreach (var k in keep) outbox.TryAdd(k);
        }

        static string Deep(Exception e) { while (e.InnerException != null) e = e.InnerException; return e.Message; }

        async Task Pump(ClientWebSocket ws, CancellationToken ct)
        {
            foreach (var s in outbox.GetConsumingEnumerable(ct)) await Send(ws, s, ct).ConfigureAwait(false);
        }
        static Task Send(ClientWebSocket ws, string s, CancellationToken ct)
        {
            return ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(s)), WebSocketMessageType.Text, true, ct);
        }
        static async Task<string> Receive(ClientWebSocket ws, CancellationToken ct)
        {
            var buf = new byte[32768];
            using (var ms = new MemoryStream())
                while (true)
                {
                    var r = await ws.ReceiveAsync(new ArraySegment<byte>(buf), ct).ConfigureAwait(false);
                    if (r.MessageType == WebSocketMessageType.Close) return null;
                    ms.Write(buf, 0, r.Count);
                    if (r.EndOfMessage) return Encoding.UTF8.GetString(ms.ToArray());
                }
        }

        void FlushHeard()
        {
            var t = heard.ToString().Trim(); heard.Clear();
            if (t.Length > 0) OnHeard(t);
        }

        bool Handle(Dictionary<string, object> msg)
        {
            var up = Json.Get(msg, "sessionResumptionUpdate");
            if (up != null && Json.Bool(up, "resumable")) handle = Json.Str(up, "newHandle") ?? handle;

            var sc = Json.Get(msg, "serverContent");
            if (sc != null)
            {
                heard.Append(Json.Str(sc, "inputTranscription", "text"));
                if (Json.Bool(sc, "interrupted")) OnInterrupted();
                foreach (var p in Json.List(sc, "modelTurn", "parts"))
                {
                    var data = Json.Str(p, "inlineData", "data");
                    if (data == null) continue;
                    FlushHeard();
                    if (DateTime.UtcNow > quietUntil) OnAudio(Convert.FromBase64String(data));
                }
                spoke.Append(Json.Str(sc, "outputTranscription", "text"));
                if (Json.Bool(sc, "turnComplete"))
                {
                    FlushHeard(); var said = spoke.ToString().Trim(); spoke.Clear();
                    if (said.Length > 0 && DateTime.UtcNow > quietUntil) OnSpoke(said);
                }
            }

            foreach (var c in Json.List(msg, "toolCall", "functionCalls"))
            {
                FlushHeard(); var call = c; var name = Json.Str(c, "name");
                // Handing work over is silent, whatever the voice model would like to add.
                if (name == "do_task") quietUntil = DateTime.UtcNow.AddSeconds(3);
                Task.Run(() =>
                {
                    string r; try { r = OnCall(name, Json.Get(call, "args")); } catch (Exception e) { r = "Failed: " + e.Message; }
                    outbox.TryAdd(Json.Write(Json.Obj("toolResponse", Json.Obj("functionResponses", new object[] { Json.Obj("id", Json.Str(call, "id"), "name", name, "response", Json.Obj("result", r)) }))));
                });
            }
            return msg.ContainsKey("goAway");
        }
    }
}
