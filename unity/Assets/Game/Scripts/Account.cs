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
        Step.In => Time.unscaledTime - asked < 4 ? "TAP AGAIN TO SIGN OUT" : "SIGNED IN",
        _ => "",
    };

    void Start() => Begin();

    public void Begin()
    {
        if (Client == "" || Make == null) return;
        login = Make();
        Run(login.Back, Step.Out);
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
