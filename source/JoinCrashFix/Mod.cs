using GDWeave;
using GDWeave.Godot;
using GDWeave.Godot.Variants;
using GDWeave.Modding;
using Serilog;

namespace JoinCrashFix;

/// <summary>
/// Fixes a crash in the base game that happens at random when a player joins (or when you enter a lobby).
///
/// SteamNetwork.gd opens a connection to every lobby member with
///     Steam.connectP2P(player_id, VIRTUAL_PORT, [])
/// The game's Steam plugin (GodotSteam) turns that options array into a list of Steam settings, but then tells Steam
/// the list has 8 entries no matter how long it really is (it passes sizeof(Array), which is 8, instead of its size).
/// With an empty array Steam reads 8 x 16 bytes from a zero-sized allocation. Usually that's harmless junk, but when
/// the allocation sits at the edge of the game's memory, steamclient64.dll reads past it and the game crashes.
///
/// This patch replaces the empty array with exactly 8 real settings, so every one of Steam's 8 reads lands on valid
/// data. The setting used is "initial connection timeout" (Steam setting 24, a 32-bit int) set to 10000 ms, Steam's
/// own default, so the connection behaves exactly as before.
/// </summary>
public class Mod : IMod {
    public Mod(IModInterface modInterface) {
        modInterface.RegisterScriptMod(new ConnectOptionsFix(modInterface.Logger));
    }

    public void Dispose() { }
}

public class ConnectOptionsFix(ILogger logger) : IScriptMod {
    // GodotSteam always tells Steam there are this many options
    private const int OptionCount = 8;

    // [config id, data type, value]: k_ESteamNetworkingConfig_TimeoutInitial, Int32 (GodotSteam type 1), 10000 ms
    private const long TimeoutInitial = 24;
    private const long TypeInt32 = 1;
    private const long TimeoutMs = 10000;

    public bool ShouldRun(string path) => path.Replace('\\', '/').Contains("/Singletons/SteamNetwork.gd");

    public IEnumerable<Token> Modify(string path, IEnumerable<Token> tokens) {
        var all = tokens.ToList();
        var output = new List<Token>(all.Count + 64);
        var patched = 0;
        var skipped = 0;

        var i = 0;
        while (i < all.Count) {
            if (!(all[i] is IdentifierToken { Name: "connectP2P" }
                  && i + 1 < all.Count
                  && all[i + 1].Type == TokenType.ParenthesisOpen)) {
                output.Add(all[i]);
                i++;
                continue;
            }

            // find the closing parenthesis of this call and the last comma at the call's own level
            var open = i + 1;
            var close = -1;
            var lastComma = -1;
            var depth = 0;
            for (var j = open; j < all.Count; j++) {
                var type = all[j].Type;
                if (type is TokenType.ParenthesisOpen or TokenType.BracketOpen or TokenType.CurlyBracketOpen) {
                    depth++;
                } else if (type is TokenType.ParenthesisClose or TokenType.BracketClose or TokenType.CurlyBracketClose) {
                    depth--;
                    if (depth == 0) {
                        close = j;
                        break;
                    }
                } else if (type == TokenType.Comma && depth == 1) {
                    lastComma = j;
                } else if (type == TokenType.Newline && depth == 0) {
                    break;
                }
            }

            // only touch the exact vanilla form: the last argument is an empty array  [ ]
            var isEmptyArrayArg = close > 0
                                  && lastComma > 0
                                  && close - lastComma == 3
                                  && all[lastComma + 1].Type == TokenType.BracketOpen
                                  && all[lastComma + 2].Type == TokenType.BracketClose;

            if (!isEmptyArrayArg) {
                // something else (another mod, or a game update) already passes options here; leave it alone
                skipped++;
                output.Add(all[i]);
                i++;
                continue;
            }

            for (var j = i; j <= lastComma; j++) output.Add(all[j]);
            output.AddRange(Options());
            output.Add(all[close]);
            i = close + 1;
            patched++;
        }

        if (patched > 0) {
            logger.Information("[JoinCrashFix] connectP2P now gets {Count} valid options ({Patched} place(s) patched) in {Path}",
                OptionCount, patched, path);
        } else {
            logger.Warning("[JoinCrashFix] could not find Steam.connectP2P(..., []) in {Path} ({Skipped} other call(s) left alone): the game or another mod changed it, so the join crash fix is NOT active",
                path, skipped);
        }

        return output;
    }

    // [ [24, 1, 10000], [24, 1, 10000], ... 8 times ]
    private static IEnumerable<Token> Options() {
        yield return new Token(TokenType.BracketOpen);
        for (var n = 0; n < OptionCount; n++) {
            if (n > 0) yield return new Token(TokenType.Comma);
            yield return new Token(TokenType.BracketOpen);
            yield return new ConstantToken(new IntVariant(TimeoutInitial));
            yield return new Token(TokenType.Comma);
            yield return new ConstantToken(new IntVariant(TypeInt32));
            yield return new Token(TokenType.Comma);
            yield return new ConstantToken(new IntVariant(TimeoutMs));
            yield return new Token(TokenType.BracketClose);
        }
        yield return new Token(TokenType.BracketClose);
    }
}
