using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace SweetOnline {
    [Serializable] public class ApiEnvelope { public bool ok; public string error; public string message; public string data; }
    [Serializable] public class ErrorEnvelope { public string error; public string message; }
    public static class Net {
        public const string BaseUrl = "https://game.aiyz.cloud/game-api";
        public static IEnumerator Get(string path, Action<string> success, Action<string> failure = null) { return Request("GET", path, null, success, failure); }
        public static IEnumerator Post(string path, string json, Action<string> success, Action<string> failure = null) { return Request("POST", path, json, success, failure); }
        static IEnumerator Request(string method, string path, string json, Action<string> success, Action<string> failure) {
            using (var req = new UnityWebRequest(BaseUrl + path, method)) {
                if (json != null) { byte[] body = Encoding.UTF8.GetBytes(json); req.uploadHandler = new UploadHandlerRaw(body); req.SetRequestHeader("Content-Type", "application/json"); }
                req.downloadHandler = new DownloadHandlerBuffer(); req.timeout = 25;
                if (Store.IsAuthenticated) req.SetRequestHeader("Authorization", "Bearer " + Store.Token);
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success) { if (failure != null) failure(req.error ?? "网络请求失败"); yield break; }
                string raw = req.downloadHandler.text;
                if (raw.Contains("\"ok\":false")) { var envelope = JsonUtility.FromJson<ErrorEnvelope>(raw); if (failure != null) failure(envelope.message ?? envelope.error ?? "请求失败"); yield break; }
                if (success != null) success(raw);
            }
        }
        public static string ExtractData(string raw) {
            int key = raw.IndexOf("\"data\""); if (key < 0) return "{}";
            int colon = raw.IndexOf(':', key); if (colon < 0) return "{}";
            int start = colon + 1; while (start < raw.Length && char.IsWhiteSpace(raw[start])) start++;
            if (start >= raw.Length) return "{}";
            char open = raw[start]; char close = open == '[' ? ']' : '}';
            if (open != '{' && open != '[') return "null";
            int depth = 0; bool quoted = false; bool escaped = false;
            for (int i = start; i < raw.Length; i++) { char c = raw[i]; if (quoted) { if (escaped) escaped = false; else if (c == '\\') escaped = true; else if (c == '\"') quoted = false; continue; } if (c == '\"') { quoted = true; continue; } if (c == open) depth++; else if (c == close && --depth == 0) return raw.Substring(start, i - start + 1); }
            return "{}";
        }
        public static string Quote(string value) { if (value == null) return "null"; return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r") + "\""; }
    }
}
