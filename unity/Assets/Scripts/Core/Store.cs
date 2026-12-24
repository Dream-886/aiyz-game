using UnityEngine;

namespace SweetOnline {
    [System.Serializable] public class UserData { public int id; public string username; public string nickname; public string avatar; public int coins; public int level; public int exp; public int wins; public int matches; public string createdAt; }
    [System.Serializable] public class ConfigData { public string minVersion; public bool maintenance; public string notice; }
    public static class Store {
        const string TokenKey = "sweet_token";
        public static string Token { get { return PlayerPrefs.GetString(TokenKey, ""); } }
        public static UserData User { get; private set; }
        public static ConfigData Config { get; private set; }
        public static bool IsAuthenticated { get { return !string.IsNullOrEmpty(Token); } }
        public static void SetToken(string token) { PlayerPrefs.SetString(TokenKey, token ?? ""); PlayerPrefs.Save(); }
        public static void ClearSession() { PlayerPrefs.DeleteKey(TokenKey); PlayerPrefs.Save(); User = null; }
        public static void SetUser(UserData user) { User = user; }
        public static void SetConfig(ConfigData config) { Config = config; }
    }
}
