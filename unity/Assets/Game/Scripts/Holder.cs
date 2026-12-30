using System;
using System.Threading.Tasks;
using UnityEngine;

// His Schizodio NFTs that are in other wallets than the game's: he shows that they are his by signing a message with the wallet they are in,
// on a page the game opens in the browser. They stay where they are. The server (workers/axe-coins) checks the signature and counts them.
public class Holder : MonoBehaviour
{
    public Account account;
    public static Action<string> Go = Application.OpenURL;

    [Serializable] class Link { public string path; }
    [Serializable] class Count { public int solana, starknet; public Wallet[] wallets; }
    [Serializable] class Wallet { public string chain, address; public int holds; }

    // is there a server to ask; without one the panel says nothing of it
    public bool Known { get; private set; }
    public int Nfts { get; private set; }
    public bool Any { get; private set; }
    public string Says => busy ? "OPENING" : failed > clock - 4 ? "NO ANSWER, TRY AGAIN" : Any ? "ADD ANOTHER WALLET" : "PROVE MY NFTS";
    bool busy, asking;
    float clock, next, failed = -99, watch = -99;
    string whose;

    void Update() => Step(Time.unscaledDeltaTime);
    public void Step(float dt)
    {
        clock += dt;
        string me = account.At == Account.Step.In ? account.Me.id : null;
        if (me != whose) { whose = me; Known = Any = busy = false; Nfts = 0; next = 0; watch = -99; }
        if (me != null && !asking && clock > next && (!Known || account.Open || watch > clock)) Look();
    }
    // back from the browser: has he signed?
    void OnApplicationFocus(bool here) { if (here && watch > clock) next = clock + .5f; }

    async void Look()
    {
        asking = true;
        string me = whose;
        try
        {
            var (code, text) = await Coins.Ask("nfts", null, await account.Token());
            if (!this) return;
            if (me == whose && code == 200)
            {
                var c = JsonUtility.FromJson<Count>(text);
                Known = true;
                Nfts = c.solana + c.starknet;
                Any = c.wallets != null && c.wallets.Length > 0;
            }
        }
        catch (Exception e) { Debug.LogWarning("AXE nfts: " + e.Message); }
        asking = false;
        next = clock + (watch > clock ? 4 : 60);
    }

    public async void Tap()
    {
        if (busy || !Known) return;
        busy = true;
        string me = whose;
        try
        {
            var (code, text) = await Coins.Ask("nfts/start", "{}", await account.Token());
            if (!this || me != whose) return;
            string path = code == 200 ? JsonUtility.FromJson<Link>(text).path : "";
            if (path.StartsWith("/prove/")) { Go(Coins.Server + path.Substring(1)); watch = clock + 600; next = clock + 4; }
            else failed = clock;
        }
        catch (Exception e) { Debug.LogWarning("AXE nfts: " + e.Message); failed = clock; }
        busy = false;
    }
}
