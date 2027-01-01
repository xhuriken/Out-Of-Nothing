using System.Text.RegularExpressions;

/// <summary>
/// Some words of Nothing move like what they say: a noise shakes, a dream waves, a joke jumps, what is big grows.
/// The same words in the two languages. At most two in a line, or nothing stands out.
/// </summary>
public static class VoiceEffects
{
    private const int MostWords = 2;

    // French puts a space before its marks
    private const string Shout = @"[ \u00a0\u202f]?!";

    private const string Shaken = @"afraid|peur|noise|bruit|boo+m|boum|ow|aïe|angry|en colère|monster|monstre|burned|brûlée?s?|too bright|trop clair|enough|ça suffit"
        + @"|(?<!not )(?<!be )hungry|(?<!pas )(?<!plus )faim";
    private const string Waved = @"flies|ça vole|dance|danse[rs]?|dream|dreamed|rêver?|rêvé|hum|chantonne|turns|tourne|in circles|en rond|sleeps?|asleep|dort|dorment|dormi|breath|souffle|respire";
    private const string Jumped = @"again" + Shout + "|encore" + Shout + "|alone" + Shout + "|toute seule" + Shout + "|together" + Shout + "|ensemble" + Shout + "|awake" + Shout + "|réveillée" + Shout
        + "|hearts" + Shout + "|cœurs" + Shout + @"|fun|drôle|ha|delicious|délicieu(?:x|se)|tasty|hello|bonjour|good morning";
    private const string Grown = @"bigger|plus grand|how big|so big|very big";

    // A tag is taken first: nothing inside of it changes
    private static readonly Regex _words = new Regex($@"<[^>]*>|\{{[^}}]*\}}|(?<![\w'])(?:(?<shake>{Shaken})|(?<wave>{Waved})|(?<bounce>{Jumped})|(?<incr>{Grown}))(?!\w)", RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly (string group, string tag)[] _effects =
    {
        ("shake", "shake a=1.4"), ("wave", "wave a=0.45 f=0.7"), ("bounce", "bounce a=0.5"), ("incr", "incr a=0.85 f=0.6")
    };

    /// <summary>
    /// Gives their movement to the words of a line.
    /// </summary>
    public static string Paint(string line)
    {
        int count = 0;
        return _words.Replace(line, match =>
        {
            if (count >= MostWords) return match.Value;

            foreach ((string group, string tag) in _effects)
            {
                if (!match.Groups[group].Success) continue;

                count++;
                return $"<{tag}>{match.Value}</{group}>";
            }
            return match.Value;
        });
    }
}
