using System;
using System.Threading.Tasks;
using UnityEngine;

// The player's account: one Google login, and with it a wallet on Solana (AXE) and one on Starknet (SCHIZODIO). Who does the login is told
// from outside (Login/PrivyLogin.cs), so the game itself knows nothing of it. Playing never needs an account.
public class Account : MonoBehaviour
{
    // both are public: they name the app at Privy, and only this game's own package name may use the client
    public const string App = "cmvfcbgsm01hj0fjgdgo2gvlr", Client = "", Scheme = "schizoaxe";

    public class Who { public string id, name, solana, starknet, starknetId, starknetKey; }
    public interface ILogin
    {
        // who is still signed in from last time, or null
        Task<Who> Back();
        Task<Who> In();
        void Out();
    }
    public static Func<ILogin> Make;
    public enum Step { Off, Out, Busy, In, Failed }

    public Step At { get; private set; } = Step.Off;
    public Who Me { get; private set; }
    ILogin login;
    int turn;
    float asked = -99, left;
    bool away;

    // what the button says; empty: no button
    public string Label => At switch
    {
        Step.Out => "SIGN IN WITH GOOGLE",
        Step.Busy => "SIGNING IN",
        Step.Failed => "NOT SIGNED IN, TAP TO TRY AGAIN",
        Step.In => Time.unscaledTime - asked < 4 ? "TAP AGAIN TO SIGN OUT" : "SIGNED IN",
        _ => "",
    };

    void Start()
    {
        if (Client == "" || Make == null) return;
        login = Make();
        Run(login.Back(), Step.Out);
    }

    public void Tap()
    {
        // the browser was closed without an answer: he may ask again
        if (At == Step.Busy && (left <= 0 || Time.unscaledTime - left < 6)) return;
        if (At == Step.In)
        {
            if (Time.unscaledTime - asked >= 4) { asked = Time.unscaledTime; return; }
            turn++;
            login.Out();
            Me = null;
            asked = -99;
            At = Step.Out;
            return;
        }
        if (At != Step.Off) Run(login.In(), Step.Failed);
    }

    // only the last try counts: an earlier one may still answer
    async void Run(Task<Who> job, Step otherwise)
    {
        int mine = ++turn;
        At = Step.Busy;
        left = 0;
        Who who = null;
        try { who = await job; }
        catch (Exception e) { Debug.LogWarning("AXE login: " + e.GetType().Name + " " + e.Message); }
        if (mine != turn) return;
        Me = who;
        At = who != null ? Step.In : otherwise;
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) away = At == Step.Busy;
        else if (away) { away = false; left = Time.unscaledTime; }
    }
}
