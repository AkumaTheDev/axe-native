using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine.Networking;

// How much AXE (Solana) and SCHIZODIO (Starknet) the player's wallets hold, read from the two chains themselves. Looking costs nothing and signs nothing.
public static class Purse
{
    const string Solana = "https://api.mainnet-beta.solana.com", Starknet = "https://starknet-rpc.publicnode.com";
    const string Axe = "8CAULa5MAw2kf27vNhZVKxuJTpx4jEJCELmyeyH5pump", Schizodio = "0xacc2fa3bb7f6a6726c14d9e142d51fe3984dbfa32b5907e1e76425177875e2";
    // the contract's own name for "how much has this address"
    const string BalanceOf = "0x2e4263afad30923c891518314c3c95dbe830a16874e8abc5777a9a20b54c76e";

    public static async Task<double> AxeOf(string address)
    {
        string a = await Ask(Solana, "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"getTokenAccountsByOwner\",\"params\":[\"" + address + "\",{\"mint\":\"" + Axe + "\"},{\"encoding\":\"jsonParsed\"}]}");
        return ReadAxe(a);
    }
    public static async Task<double> SchizodioOf(string address)
    {
        string a = await Ask(Starknet, "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"starknet_call\",\"params\":{\"request\":{\"contract_address\":\"" + Schizodio + "\",\"entry_point_selector\":\"" + BalanceOf + "\",\"calldata\":[\"" + address + "\"]},\"block_id\":\"latest\"}}");
        return ReadSchizodio(a);
    }

    // an answer that is not one must never look like an empty wallet
    public static double ReadAxe(string answer)
    {
        if (!Regex.IsMatch(answer, "\"value\"\\s*:\\s*\\[")) throw new Exception("no answer about AXE");
        var sum = BigInteger.Zero;
        foreach (Match m in Regex.Matches(answer, "\"amount\"\\s*:\\s*\"(\\d+)\"")) sum += BigInteger.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        return (double)sum / 1e6;
    }
    public static double ReadSchizodio(string answer)
    {
        var m = Regex.Match(answer, "\"result\"\\s*:\\s*\\[\\s*\"0x([0-9a-fA-F]+)\"\\s*,\\s*\"0x([0-9a-fA-F]+)\"");
        if (!m.Success) throw new Exception("no answer about SCHIZODIO");
        BigInteger Hex(int i) => BigInteger.Parse("0" + m.Groups[i].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return (double)(Hex(1) + (Hex(2) << 128)) / 1e18;
    }

    // never more than there is: cut, not rounded
    public static string Say(double much)
    {
        if (much >= 100) return Math.Floor(much).ToString("#,0", CultureInfo.InvariantCulture);
        if (much >= 1) return (Math.Floor(much * 100) / 100).ToString("0.##", CultureInfo.InvariantCulture);
        return much > 0 && much < .0001 ? "< 0.0001" : (Math.Floor(much * 1e4) / 1e4).ToString("0.####", CultureInfo.InvariantCulture);
    }
    public static string Short(string address) => string.IsNullOrEmpty(address) ? "-" : address.Length < 14 ? address : address.Substring(0, 6) + "..." + address.Substring(address.Length - 4);

    static async Task<string> Ask(string where, string what)
    {
        using var r = new UnityWebRequest(where, "POST") { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(what)), downloadHandler = new DownloadHandlerBuffer(), timeout = 20 };
        r.SetRequestHeader("Content-Type", "application/json");
        var go = r.SendWebRequest();
        while (!go.isDone) await Task.Yield();
        if (r.result != UnityWebRequest.Result.Success) throw new Exception(r.responseCode + " " + r.error);
        return r.downloadHandler.text;
    }
}
