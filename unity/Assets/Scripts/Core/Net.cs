using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace SweetOnline {
    /// <summary> 一次请求的结果。Success=true 时 Data 为 data 字段的原始 JSON 文本（对象或数组原文）；否则 Message 为可展示的中文错误。 </summary>
    public class ApiResult {
        public bool Success;
        public string Code = "";
        public string Message = "";
        public string Data = "";
    }

    public static class Net {
        public const string BaseUrl = "https://game.aiyz.cloud/game-api";
        public const int DefaultTimeout = 15;
        public const int AuthTimeout = 25;

        public static IEnumerator Get(string path, Action<ApiResult> done) { return Request("GET", path, null, DefaultTimeout, done); }
        public static IEnumerator Post(string path, string json, Action<ApiResult> done) { return Request("POST", path, json == null ? "{}" : json, DefaultTimeout, done); }
        public static IEnumerator GetAuth(string path, Action<ApiResult> done) { return Request("GET", path, null, AuthTimeout, done); }
        public static IEnumerator PostAuth(string path, string json, Action<ApiResult> done) { return Request("POST", path, json == null ? "{}" : json, AuthTimeout, done); }

        static IEnumerator Request(string method, string path, string json, int timeout, Action<ApiResult> done) {
            var result = new ApiResult();
            using (var req = new UnityWebRequest(BaseUrl + path, method)) {
                if (json != null) {
                    byte[] body = Encoding.UTF8.GetBytes(json);
                    req.uploadHandler = new UploadHandlerRaw(body);
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                req.downloadHandler = new DownloadHandlerBuffer();
                req.timeout = timeout;
                req.SetRequestHeader("Accept", "application/json");
                if (Store.IsAuthenticated) req.SetRequestHeader("Authorization", "Bearer " + Store.Token);
                yield return req.SendWebRequest();

                string raw = req.downloadHandler != null ? req.downloadHandler.text : "";
                if (req.result != UnityWebRequest.Result.Success && string.IsNullOrEmpty(raw)) {
                    result.Message = NetworkMessage(req.error);
                    result.Code = "network_error";
                } else {
                    ParseEnvelope(raw, result);
                }
            }
            if (done != null) done(result);
        }

        static string NetworkMessage(string error) {
            string e = error ?? "";
            if (e.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0 || e.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0) return "请求超时，请检查网络后重试";
            if (e.IndexOf("resolve", StringComparison.OrdinalIgnoreCase) >= 0) return "无法连接服务器，请检查网络";
            return "网络异常，请稍后再试";
        }

        // ---- 顶层 JSON 扫描：不依赖 JsonUtility（它不能解析顶层数组），直接按结构取字段原文 ----

        static void SkipWs(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static int SkipValue(string s, int i) {
            SkipWs(s, ref i);
            if (i >= s.Length) return i;
            char c = s[i];
            if (c == '"') return SkipString(s, i);
            if (c == '{' || c == '[') {
                char open = c, close = c == '{' ? '}' : ']';
                int depth = 0; bool quoted = false, escaped = false;
                for (; i < s.Length; i++) {
                    char ch = s[i];
                    if (quoted) {
                        if (escaped) escaped = false;
                        else if (ch == '\\') escaped = true;
                        else if (ch == '"') quoted = false;
                        continue;
                    }
                    if (ch == '"') { quoted = true; continue; }
                    if (ch == open) depth++;
                    else if (ch == close && --depth == 0) return i + 1;
                }
                return s.Length;
            }
            while (i < s.Length && s[i] != ',' && s[i] != '}' && s[i] != ']' && !char.IsWhiteSpace(s[i])) i++;
            return i;
        }

        static int SkipString(string s, int i) {
            i++; // opening quote
            while (i < s.Length) {
                char c = s[i];
                if (c == '\\') { i += 2; continue; }
                if (c == '"') return i + 1;
                i++;
            }
            return s.Length;
        }

        static string ReadString(string s, ref int i) {
            SkipWs(s, ref i);
            if (i >= s.Length || s[i] != '"') return null;
            int start = i;
            i = SkipString(s, i);
            string token = s.Substring(start, i - start);
            // 交给 JsonUtility 做转义还原：包一层 {"v":...}
            var box = JsonUtility.FromJson<StrBox>("{\"v\":" + token + "}");
            return box == null ? "" : box.v;
        }

        [Serializable] class StrBox { public string v; }

        /// <summary> 解析 {ok, data, error, message}。成功时 Data 为 data 的原始 JSON 文本；失败时优先展示 message。 </summary>
        public static void ParseEnvelope(string raw, ApiResult result) {
            if (string.IsNullOrEmpty(raw)) { result.Success = false; result.Code = "empty_response"; result.Message = "服务器没有返回内容"; return; }
            int i = 0;
            SkipWs(raw, ref i);
            if (i >= raw.Length || raw[i] != '{') {
                result.Success = false; result.Code = "bad_response"; result.Message = "服务器返回异常，请稍后再试";
                return;
            }
            bool ok = false, hasOk = false;
            string error = "", message = "", data = null;
            i++; // {
            while (i < raw.Length) {
                SkipWs(raw, ref i);
                if (i >= raw.Length || raw[i] == '}') break;
                if (raw[i] == ',') { i++; continue; }
                string key = ReadString(raw, ref i);
                if (key == null) break;
                SkipWs(raw, ref i);
                if (i >= raw.Length || raw[i] != ':') break;
                i++;
                SkipWs(raw, ref i);
                int valueStart = i;
                int valueEnd = SkipValue(raw, i);
                string valueText = raw.Substring(valueStart, Mathf.Min(valueEnd, raw.Length) - valueStart);
                i = valueEnd;
                switch (key) {
                    case "ok": hasOk = valueText == "true"; ok = hasOk; break;
                    case "error": error = Unquote(valueText); break;
                    case "message": message = Unquote(valueText); break;
                    case "data": data = valueText; break;
                }
            }
            if (ok) {
                result.Success = true;
                result.Code = "";
                result.Message = "";
                result.Data = data ?? "";
                return;
            }
            result.Success = false;
            result.Code = error;
            result.Message = string.IsNullOrEmpty(message) ? Friendly(error) : message;
        }

        static string Unquote(string token) {
            if (string.IsNullOrEmpty(token)) return "";
            if (token[0] != '"') return token;
            var box = JsonUtility.FromJson<StrBox>("{\"v\":" + token + "}");
            return box == null ? "" : box.v;
        }

        /// <summary> 401/unauthorized 表示会话失效，需要回登录页。 </summary>
        public static bool IsUnauthorized(ApiResult r) { return r != null && !r.Success && r.Code == "unauthorized"; }

        public static string Friendly(string code) {
            switch (code) {
                case "invalid_username": return "用户名需 3-20 位字母、数字或下划线";
                case "invalid_password": return "密码需 6-64 位";
                case "invalid_nickname": return "昵称需 1-16 个字符";
                case "username_taken": return "用户名已被注册";
                case "bad_credentials": return "用户名或密码错误";
                case "banned": return "账号已被封禁";
                case "unauthorized": return "登录已过期，请重新登录";
                case "already_checked": return "今天已经签到过了";
                case "already_owned": return "已经拥有该物品";
                case "insufficient_coins": return "金币不足";
                case "not_completed": return "还没达到领取条件";
                case "already_claimed": return "奖励已经领取过了";
                case "not_found": return "内容不存在";
                case "invalid_params": return "参数不合法";
                case "server_error": return "服务器开小差了，稍后再试";
                default: return "请求失败，请稍后再试";
            }
        }

        public static string Quote(string value) {
            if (value == null) return "null";
            var sb = new StringBuilder(value.Length + 2);
            sb.Append('"');
            for (int i = 0; i < value.Length; i++) {
                char c = value[i];
                switch (c) {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4")); else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
            return sb.ToString();
        }

        /// <summary> 把顶层 JSON 数组包成 {"items":[...]}，供 JsonUtility 解析。 </summary>
        public static string WrapArray(string arrayJson) {
            if (string.IsNullOrEmpty(arrayJson)) return "{\"items\":[]}";
            return "{\"items\":" + arrayJson + "}";
        }

        /// <summary> data 为数组时返回数组原文；否则返回空串。 </summary>
        public static string AsArray(string data) {
            if (string.IsNullOrEmpty(data)) return "";
            int i = 0; SkipWs(data, ref i);
            return (i < data.Length && data[i] == '[') ? data : "";
        }
    }
}
