using System.IO;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace VPet.ModMaker.Models;

public sealed partial class FontModel : ObservableModelBase
{
    private const double MinGlyphCoverage = 0.9;

    private const string LatinUpperChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string LatinLowerChars = "abcdefghijklmnopqrstuvwxyz";

    // 仅简体常用字（区别于繁体与日韩汉字）
    private const string ZhHansChars =
        "这为国来们时会发动说产种后学经进着电实两体机当点从业开还义关线数么质变条没结问建无系提题程展员总设管长头资边级统组计论运农区强决战则据处队给门导压争阶术联认权证改转单风车务万达积议声报类离华确张马节话";

    // 繁体对应字形（区别于仅简体字体）
    private const string ZhHantFormChars =
        "這為國來們時會發動說產種後學經進著電實兩體機當點從業開還義關線數麼質變條沒結問建無系提題程展員總設管長頭資邊級統組計論運農區強決戰則據處隊給門導壓爭階術聯認權證改轉單風車務萬達積議聲報類離華確張馬節話";

    // 繁体中文常用口语字（区别于日文/韩文字体）
    private const string ZhHantDistinctChars =
        "妳啥咱倆搞蹦趴囉唷喔啦嘛嗯哼嘿嗨嘟蹭踹摳拎撿丟砸躲瞅嚥嚷哄騙傻髒燙鬆擠窄脆嫩嗎呢吧啊哪誰裡幫讓";

    // 日文假名（平假名 + 片假名）与常用日文新字体/国字
    private const string JaKanaChars =
        "あいうえおかきくけこさしすせそたちつてとなにぬねのはひふへほまみむめもやゆよらりるれろわをんアイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワヲン";

    private const string JaKanjiChars =
        "込働畑辻咲栃枠峠匂戻払扱抜択拡拝拠挙挿揺摂撃操擬斎暁桜検権欲歳残殴殻沢浄浅浜涙渇済渋渓滝滞潜瀬焼煙犠独狭狩献獣畳県砕祈祉祥禅禍稲穂穏粋糾紛紡紺絵絶継維綱綻綿締緩緯縁縄縛縦縫縮績繊繕繭繰罵罷";

    private const string KoHangulChars =
        "가나다라마바사아자차카타파하한글대한민국사랑합니다감사합니다";

    private const string RuUpperChars = "АБВГДЕЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ";
    private const string RuLowerChars = "абвгдежзийклмнопрстуфхцчшщъыьэюя";

    private const string ElUpperChars = "ΑΒΓΔΕΖΗΘΙΚΛΜΝΞΟΠΡΣΤΥΦΧΨΩ";
    private const string ElLowerChars = "αβγδεζηθικλμνξοπρστυφχψω";

    private const string ViChars =
        "ĂÂĐÊÔƠƯăâđêôơưÀẢÃÁẠẰẲẴẮẶÈẺẼÉẸỀỂỄẾỆÌỈĨÍỊÒỎÕÓỌỒỔỖỐỘỜỞỠỚỢÙỦŨÚỤỪỬỮỨỰỲỶỸÝỴ";

    private const string ThChars = "กขคฆงจฉชซฌญฎฏฐฑฒณดตถทธนบปผฝพฟภมยรลวศษสหฬอฮ";
    private const string ArChars = "ابتثجحخدذرزسشصضطظعغفقكلمنهوي";
    private const string HeChars = "אבגדהוזחטיכלמנסעפצקרשת";
    private const string HiChars = "अआइईउऊएऐओऔकखगघचछजझटठडढतथदधनपफबभमयरलवशषसह";

    public FontModel(string file)
    {
        var fullPath = Path.GetFullPath(file);
        Name = Path.GetFileNameWithoutExtension(fullPath);
        Font =
            Fonts.GetFontFamilies(fullPath).FirstOrDefault()
            ?? throw new InvalidDataException($"无法从字体文件加载字体: {file}");
        FullName = file;
        SupportedCultures = DetectSupportedCultures(Font, new Uri(fullPath));
    }

    [ObservableProperty]
    public string Name { get; set; }

    public FontFamily Font { get; }

    public string FullName { get; }

    public string SupportedCultures { get; }

    public static string SampleText { get; } =
        "abcdefghijklmnopqrstuvwxyz ABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890.:,; ' \" (!?) +-*/=";

    private static string DetectSupportedCultures(FontFamily fontFamily, Uri fontUri)
    {
        var glyphTypeface = TryGetGlyphTypeface(fontFamily, fontUri);
        if (glyphTypeface is null)
            return string.Join(", ", fontFamily.FamilyNames.Keys.Select(k => k.IetfLanguageTag));

        var cmap = glyphTypeface.CharacterToGlyphMap;
        var cultures = new List<string>();

        if (HasAllChars(cmap, LatinUpperChars) || HasAllChars(cmap, LatinLowerChars))
            cultures.Add("en");
        if (HasEnoughCoverage(cmap, ZhHansChars))
            cultures.Add("zh-Hans");
        if (HasEnoughCoverage(cmap, ZhHantFormChars) && HasEnoughCoverage(cmap, ZhHantDistinctChars))
            cultures.Add("zh-Hant");
        if (HasEnoughCoverage(cmap, JaKanaChars) && HasEnoughCoverage(cmap, JaKanjiChars))
            cultures.Add("ja");
        if (HasEnoughCoverage(cmap, KoHangulChars))
            cultures.Add("ko");
        if (HasEnoughCoverage(cmap, RuUpperChars) || HasEnoughCoverage(cmap, RuLowerChars))
            cultures.Add("ru");
        if (HasEnoughCoverage(cmap, ElUpperChars) || HasEnoughCoverage(cmap, ElLowerChars))
            cultures.Add("el");
        if (HasEnoughCoverage(cmap, ViChars))
            cultures.Add("vi");
        if (HasEnoughCoverage(cmap, ThChars))
            cultures.Add("th");
        if (HasEnoughCoverage(cmap, ArChars))
            cultures.Add("ar");
        if (HasEnoughCoverage(cmap, HeChars))
            cultures.Add("he");
        if (HasEnoughCoverage(cmap, HiChars))
            cultures.Add("hi");

        return string.Join(", ", cultures);
    }

    private static GlyphTypeface? TryGetGlyphTypeface(FontFamily fontFamily, Uri fontUri)
    {
        foreach (var typeface in fontFamily.GetTypefaces())
        {
            if (typeface.TryGetGlyphTypeface(out var glyphTypeface))
                return glyphTypeface;
        }

        try
        {
            return new GlyphTypeface(fontUri);
        }
        catch
        {
            return null;
        }
    }

    private static bool HasAllChars(IDictionary<int, ushort> cmap, string chars)
    {
        foreach (var ch in chars)
        {
            if (cmap.ContainsKey(ch) is false)
                return false;
        }
        return true;
    }

    private static bool HasEnoughCoverage(IDictionary<int, ushort> cmap, string chars)
    {
        if (chars.Length == 0)
            return false;
        var hit = 0;
        foreach (var ch in chars)
        {
            if (cmap.ContainsKey(ch))
                hit++;
        }
        return (double)hit / chars.Length >= MinGlyphCoverage;
    }
}
