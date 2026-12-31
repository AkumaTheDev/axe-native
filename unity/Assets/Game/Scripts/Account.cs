using System;
using System.Threading.Tasks;
using UnityEngine;

// The player's account: one Google login, and with it a wallet on Solana (AXE) and one on Starknet (SCHIZODIO). Who does the login is told
// from outside (Login/PrivyLogin.cs), so the game itself knows nothing of it. Playing never needs an account.
public class Account : MonoBehaviour
{
    // both are public: they name the app at Privy, and only this game's own package name may use the client
    public const string App = "cmvfcbgsm01hj0fjgdgo2gvlr", Client = "client-WY6eqzMjNTxYQQZv7KrjnEpQzQs8EZjrbSek1cA33pqNz", Scheme = "schizoaxe";

    public class Who { public string id, name, solana, starknet, starknetId, starknetKey; }
    public interface ILogin
    {
        // who is still signed in from last time, or null
        Task<Who> Back();
        Task<Who> In();
        void Out();
        // what proves to a server of ours who he is; it is good for an hour and says nothing else
        Task<string> Token();
    }
    public static Func<ILogin> Make;
    public enum Step { Off, Out, Busy, In, Failed }

    public Step At { get; private set; } = Step.Off;
    public Who Me { get; private set; }
    ILogin login;
    // what went wrong, short enough for the button
    string why = "";
    int turn;
    float asked = -99, left;
    bool away;

    // what the button says; empty: no button
    public string Label => At switch
    {
        Step.Out => "SIGN IN WITH GOOGLE",
        Step.Busy => "SIGNING IN",
        Step.Failed => why == "" ? "NOT SIGNED IN, TAP TO TRY AGAIN" : "TRY AGAIN: " + why,
        Step.In => "MY WALLETS",
        _ => "",
    };

    // ---- his wallets, shown under the button: what each coin's says, "..." while it is asked, "?" when nobody answers
    public bool Open { get; private set; }
    public string Axe { get; private set; } = "...";
    public string Schizodio { get; private set; } = "...";
    public string Leaving => Time.unscaledTime - asked < 4 ? "TAP AGAIN TO SIGN OUT" : "SIGN OUT";
    public static Func<string, Task<double>> AxeOf = Purse.AxeOf, SchizodioOf = Purse.SchizodioOf;
    const float Every = 20;
    float counted;

    void Update() { if (Open && Time.unscaledTime - counted > Every) Count(); }

    void Count()
    {
        counted = Time.unscaledTime;
        Look(AxeOf, Me.solana, s => Axe = s, Axe);
        Look(SchizodioOf, Me.starknet, s => Schizodio = s, Schizodio);
    }
    async void Look(Func<string, Task<double>> ask, string address, Action<string> tell, string was)
    {
        int mine = turn;
        string says;
        try { says = Purse.Say(await ask(address)); }
        // an old number is better than none
        catch (Exception e) { Debug.LogWarning("AXE wallet: " + e.Message); says = was == "..." ? "?" : was; }
        if (mine == turn) tell(says);
    }

    public Task<string> Token() => At == Step.In ? login.Token() : Task.FromResult<string>(null);
    // something has come into his wallets
    public void Fresh() { if (Open) Count(); }

    // signing out asks twice
    public void Leave()
    {
        if (At != Step.In) return;
        if (Time.unscaledTime - asked >= 4) { asked = Time.unscaledTime; return; }
        turn++;
        login.Out();
        Me = null;
        Open = false;
        Axe = Schizodio = "...";
        asked = -99;
        At = Step.Out;
    }

    void Start() => Begin();

    public void Begin()
    {
        if (Client == "" || Make == null) return;
        login = Make();
        Run(login.Back, Step.Out);
    }

    public void Shut() => Open = false;

    public void Tap()
    {
        // the browser was closed without an answer: he may ask again
        if (At == Step.Busy && (left <= 0 || Time.unscaledTime - left < 6)) return;
        if (At == Step.In)
        {
            Open = !Open;
            asked = -99;
            if (Open) Count();
            return;
        }
        if (At != Step.Off) Run(login.In, Step.Failed);
    }

    // only the last try counts: an earlier one may still answer
    async void Run(Func<Task<Who>> job, Step otherwise)
    {
        int mine = ++turn;
        At = Step.Busy;
        left = 0;
        why = "";
        Who who = null;
        string fault = "";
        try { who = await job(); }
        catch (Exception e) { Debug.LogWarning("AXE login: " + e.GetType().Name + " " + e.Message); fault = e.Message.ToUpperInvariant(); }
        if (mine != turn) return;
        why = fault.Length > 42 ? fault.Substring(0, 42) : fault;
        Me = who;
        At = who != null ? Step.In : otherwise;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) away = At == Step.Busy;
        else if (away) { away = false; left = Time.unscaledTime; }
    }
}
