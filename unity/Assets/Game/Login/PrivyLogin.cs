using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using Privy.Auth;
using Privy.Auth.Models;
using Privy.Auth.OAuth;
using Privy.Config;
using Privy.Core;
using UnityEngine;
using UnityEngine.Networking;

// The login by Privy (Plugins/Privy, their own kit). The kit makes the Solana wallet; it does not know Starknet, so that one is made and signed
// with as Privy's web kit does it: in the player's own name, with nothing secret in the game.
public class PrivyLogin : Account.ILogin
{
    const string Api = "https://auth.privy.io/api/v1/";
    readonly IPrivy privy = PrivyManager.Initialize(new PrivyConfig { AppId = Account.App, ClientId = Account.Client });

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Offer() => Account.Make = () => new PrivyLogin();

    public async Task<Account.Who> Back() => await privy.GetAuthState() == AuthState.Authenticated ? await Wallets() : null;

    public async Task<Account.Who> In()
    {
        if (await privy.GetAuthState() != AuthState.Authenticated && await privy.OAuth.LoginWithProvider(OAuthProvider.Google, Account.Scheme + "://login") != AuthState.Authenticated) return null;
        return await Wallets();
    }

    public void Out() => privy.Logout();

    public async Task<string> Token() => await (await privy.GetUser() ?? throw new Exception("not signed in")).GetAccessToken();

    async Task<Account.Who> Wallets()
    {
        var user = await privy.GetUser();
        if (user == null) return null;
        var who = new Account.Who { id = user.Id, name = user.LinkedAccounts.OfType<GoogleAccount>().FirstOrDefault()?.Name };
        var sol = user.EmbeddedSolanaWallets.FirstOrDefault() ?? await user.CreateSolanaWallet();
        who.solana = sol.Address;
        var stark = Starknet(await Ask("GET", "users/me", null, user));
        if (stark == null)
        {
            // asked twice for the same player, Privy answers with the same wallet
            await Ask("POST", "wallets", new JObject { ["chain_type"] = "starknet" }, user, ("privy-idempotency-key", "starknet-" + user.Id));
            stark = Starknet(await Ask("GET", "users/me", null, user)) ?? throw new Exception("the Starknet wallet is not in the account");
        }
        who.starknet = (string)stark["address"];
        who.starknetId = (string)stark["id"];
        who.starknetKey = (string)stark["public_key"];
        return who;
    }

    static JToken Starknet(JObject answer)
    {
        // an answer in another shape must never look like "he has none": that would make a second one
        var all = (answer["user"] ?? answer)["linked_accounts"] as JArray ?? throw new Exception("no list of accounts from Privy");
        return all.FirstOrDefault(a => (string)a["type"] == "wallet" && (string)a["chain_type"] == "starknet");
    }

    // the player's signature under a Starknet hash (0x…)
    public async Task<string> Sign(Account.Who who, string hash)
    {
        var user = await privy.GetUser() ?? throw new Exception("not signed in");
        string path = "wallets/" + who.starknetId + "/raw_sign";
        var body = new JObject { ["params"] = new JObject { ["hash"] = hash } };
        // what Privy wants signed by the player's own key: the whole request, its names in order (RFC 8785)
        var request = new JObject { ["body"] = body, ["headers"] = new JObject { ["privy-app-id"] = Account.App }, ["method"] = "POST", ["url"] = Api + path, ["version"] = 1 };
        string by = await user.GenerateAuthorizationSignature(Encoding.UTF8.GetBytes(request.ToString(Newtonsoft.Json.Formatting.None)));
        return (string)(await Ask("POST", path, body, user, ("privy-authorization-signature", by)))["data"]?["signature"] ?? throw new Exception("no signature");
    }

    // right after a login Privy is asked several things at once and may say "too many" (429): then it is asked again a little later
    static async Task<JObject> Ask(string how, string path, JObject body, IPrivyUser user, params (string name, string value)[] more)
    {
        for (int wait = 1500; ; wait *= 2)
        {
            var (answer, code, error) = await Once(how, path, body, user, more);
            if (answer != null) return JObject.Parse(answer);
            if (code != 429 || wait > 12000) throw new Exception($"{how} {path.Split('/')[0]}: {code} {error}");
            await Task.Delay(wait);
        }
    }

    static async Task<(string answer, long code, string error)> Once(string how, string path, JObject body, IPrivyUser user, (string name, string value)[] more)
    {
        using var r = new UnityWebRequest(Api + path, how) { downloadHandler = new DownloadHandlerBuffer(), timeout = 30 };
        if (body != null) r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Newtonsoft.Json.Formatting.None)));
        r.SetRequestHeader("Content-Type", "application/json");
        r.SetRequestHeader("Authorization", "Bearer " + await user.GetAccessToken());
        r.SetRequestHeader("privy-app-id", Account.App);
        r.SetRequestHeader("privy-client-id", Account.Client);
        r.SetRequestHeader("x-native-app-identifier", Application.identifier);
        foreach (var (name, value) in more) r.SetRequestHeader(name, value);
        var go = r.SendWebRequest();
        while (!go.isDone) await Task.Yield();
        return (r.result == UnityWebRequest.Result.Success ? r.downloadHandler.text : null, r.responseCode, r.error);
    }
}
