using System.Collections.Frozen;
using System.Collections.Immutable;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using HKW.HKWUtils;
using HKW.HKWUtils.Extensions;
using HKW.HKWUtils.Observable;
using HKW.MVVM;
using LinePutScript.Localization.WPF;
using VPet_Simulator.Core;
using VPet.ModMaker.ViewModels;
using static VPet_Simulator.Core.GraphInfo;
using static VPet_Simulator.Core.IGameSave;

namespace VPet.ModMaker.Models;

/// <summary>
/// 多类型动画模型
/// </summary>
public sealed partial class AnimeTypeModel : ObservableModelBase, IAnimeModel
{
    /// <inheritdoc/>
    public AnimeTypeModel() { }

    /// <inheritdoc/>
    /// <param name="model">模型</param>
    public AnimeTypeModel(AnimeTypeModel model)
        : this()
    {
        // GraphType 的默认值是 Common。必须先赋值，再写 Name，
        // 否则 OnNameChanged 会把显示 ID 算成 Common_名称。
        GraphType = model.GraphType;
        Name = model.Name;
        UpdateID();
        foreach (var anime in model.HappyAnimes)
            HappyAnimes.Add(anime.Clone());
        foreach (var anime in model.NomalAnimes)
            NomalAnimes.Add(anime.Clone());
        foreach (var anime in model.PoorConditionAnimes)
            PoorConditionAnimes.Add(anime.Clone());
        foreach (var anime in model.IllAnimes)
            IllAnimes.Add(anime.Clone());
    }

    /// <inheritdoc/>
    /// <param name="graphType">动画类型</param>
    /// <param name="path">路径</param>
    public AnimeTypeModel(GraphInfo.GraphType graphType, string path)
    {
        GraphType = graphType;
        Name = Path.GetFileName(path);

        if (graphType.IsSingleTypeGraph())
            LoadDefault(path);
        else if (graphType.IsMultiTypeGraph())
            LoadMultiType(path);
        else
            throw new ArgumentException("未知动画类型");
    }

    /// <summary>
    /// 动作类型
    /// </summary>
    public static ImmutableArray<GraphInfo.GraphType> GraphTypes =>
        EnumInfo<GraphInfo.GraphType>.StaticValues;

    /// <summary>
    /// 动画类型
    /// </summary>
    public static ImmutableArray<GraphInfo.AnimatType> AnimatTypes =>
        EnumInfo<GraphInfo.AnimatType>.StaticValues;

    /// <summary>
    /// 多阶段动画类型（不含 Single）
    /// </summary>
    public static ImmutableArray<EnumInfo<GraphInfo.AnimatType>> MultiStageAnimatTypes { get; } =
    [
        EnumInfo<GraphInfo.AnimatType>.GetInfo(GraphInfo.AnimatType.A_Start),
        EnumInfo<GraphInfo.AnimatType>.GetInfo(GraphInfo.AnimatType.B_Loop),
        EnumInfo<GraphInfo.AnimatType>.GetInfo(GraphInfo.AnimatType.C_End),
    ];

    /// <summary>
    /// 模式类型
    /// </summary>
    public static ImmutableArray<ModeType> ModeTypes => EnumInfo<ModeType>.StaticValues;

    /// <summary>
    /// 含有名称的动画列表, 即能命名的动画类型, 例如 Work_Read, Work_Clean
    /// </summary>
    public static FrozenSet<GraphInfo.GraphType> NamedAnimes { get; } =
        FrozenSet.ToFrozenSet([
            GraphInfo.GraphType.Common,
            GraphInfo.GraphType.Work,
            GraphInfo.GraphType.Idel,
            GraphInfo.GraphType.Move,
            GraphInfo.GraphType.Say,
        ]);

    #region Property
    /// <summary>
    /// ID
    /// </summary>
    [ObservableProperty]
    public string ID { get; set; } = string.Empty;

    /// <summary>
    /// 名称
    /// </summary>
    [ObservableProperty]
    public string Name { get; set; } = string.Empty;

    partial void OnNameChanged(string oldValue, string newValue)
    {
        UpdateID();
    }

    /// <summary>
    /// 动作类型
    /// </summary>
    [ObservableProperty]
    public GraphInfo.GraphType GraphType { get; set; }

    partial void OnGraphTypeChanged(GraphInfo.GraphType oldValue, GraphInfo.GraphType newValue)
    {
        UpdateID();
    }

    /// <summary>
    /// 按当前动作类型和名称刷新列表显示用的 ID。保存仍使用 GraphType 与 Name。
    /// </summary>
    private void UpdateID()
    {
        if (GraphType.IsNamedGraph())
            ID = $"{GraphType}_{Name}";
        else
            ID = GraphType.ToString();
    }
    #endregion

    /// <summary>
    /// 开心动画
    /// </summary>
    public ObservableList<AnimeModel> HappyAnimes { get; } = [];

    /// <summary>
    /// 普通动画 (默认)
    /// </summary>
    public ObservableList<AnimeModel> NomalAnimes { get; } = [];

    /// <summary>
    /// 低状态动画
    /// </summary>
    public ObservableList<AnimeModel> PoorConditionAnimes { get; } = [];

    /// <summary>
    /// 生病动画
    /// </summary>
    public ObservableList<AnimeModel> IllAnimes { get; } = [];

    /// <summary>
    /// 载入动画
    /// </summary>
    public void LoadTypeAnime()
    {
        foreach (var anime in HappyAnimes)
            anime.LoadAnime();
        foreach (var anime in NomalAnimes)
            anime.LoadAnime();
        foreach (var anime in PoorConditionAnimes)
            anime.LoadAnime();
        foreach (var anime in IllAnimes)
            anime.LoadAnime();
    }

    /// <summary>
    /// 清除动画
    /// </summary>
    public void Clear()
    {
        HappyAnimes.Clear();
        NomalAnimes.Clear();
        PoorConditionAnimes.Clear();
        IllAnimes.Clear();
    }

    #region Load
    /// <summary>
    /// 默认载入方式 (只有一个动画类型 <see cref="GraphInfo.AnimatType.Single"/>)
    /// </summary>
    /// <param name="path">路径</param>
    private void LoadDefault(string path)
    {
        foreach (var dir in Directory.EnumerateDirectories(path))
        {
            var dirName = Path.GetFileName(dir);
            if (
                dirName.Contains(
                    nameof(ModeType.Happy),
                    StringComparison.InvariantCultureIgnoreCase
                )
            )
            {
                AddAnime(HappyAnimes, dir);
            }
            else if (
                dirName.Contains(
                    nameof(ModeType.Nomal),
                    StringComparison.InvariantCultureIgnoreCase
                )
            )
            {
                AddAnime(NomalAnimes, dir);
            }
            else if (
                dirName.Contains(
                    nameof(ModeType.PoorCondition),
                    StringComparison.InvariantCultureIgnoreCase
                )
            )
            {
                AddAnime(PoorConditionAnimes, dir);
            }
            else if (
                dirName.Contains(nameof(ModeType.Ill), StringComparison.InvariantCultureIgnoreCase)
            )
            {
                AddAnime(IllAnimes, dir);
            }
        }
        if (Directory.EnumerateFiles(path).Any())
        {
            AddAnime(NomalAnimes, path);
        }
    }

    /// <summary>
    /// 有多个动画类型的载入方式
    /// </summary>
    /// <param name="path">路径</param>
    private void LoadMultiType(string path)
    {
        foreach (var dir in Directory.EnumerateDirectories(path))
        {
            var dirName = Path.GetFileName(dir);
            var dirInfo = dirName.Split(
                NativeUtils.Underscore,
                StringSplitOptions.RemoveEmptyEntries
            );
            if (dirInfo.Length == 3)
            {
                // 判断 A_1_Happy 类型文件夹
                var typeName = dirInfo[0];
                var modeName = dirInfo[2];
                var type = GetAnimatType(typeName[0]);
                var mode = Enum.Parse<ModeType>(Path.GetFileName(modeName), true);
                AddAnimeForModeType(dir, mode, type);
            }
            else if (dirInfo.Length == 2)
            {
                // 判断 A_Happy 类型文件夹
                var typeName = dirInfo[0];
                var modeName = dirInfo[1];
                var type = GetAnimatType(typeName[0]);
                // 判断 Happy_A 类型文件夹
                if (type is AnimatType.Single)
                {
                    var temp = GetAnimatType(modeName[0]);
                    if (temp is not AnimatType.Single)
                    {
                        modeName = typeName;
                        type = temp;
                    }
                    else if (
                        modeName.Length > 1
                        && (
                            Enum.TryParse<ModeType>(typeName, out var imode)
                            || Enum.TryParse<ModeType>(modeName, out imode)
                        )
                    )
                    {
                        foreach (var idir in Directory.EnumerateDirectories(dir))
                        {
                            var idirName = Path.GetFileName(idir)
                                .Split('_', StringSplitOptions.RemoveEmptyEntries)[0];
                            AddAnimeForModeType(idir, imode, GetAnimatType(idirName[0]));
                        }
                        continue;
                    }
                }

                var mode = Enum.Parse<ModeType>(Path.GetFileName(modeName), true);
                AddAnimeForModeType(dir, mode, type);
            }
            else if (Enum.TryParse<ModeType>(dirName, true, out var mode))
            {
                // 判断 Happy/A 型文件夹
                foreach (var typePath in Directory.EnumerateDirectories(dir))
                {
                    var type = GetAnimatType(
                        Path.GetFileName(typePath).Split(NativeUtils.Underscore).First()[0]
                    );
                    AddAnimeForModeType(typePath, mode, type);
                }
            }
            else
            {
                var type = GetAnimatType(dirName[0]);
                // 判断 A/Happy 文件夹
                if (Directory.EnumerateDirectories(dir).Any())
                {
                    foreach (var modePath in Directory.EnumerateDirectories(dir))
                    {
                        mode = Enum.Parse<ModeType>(
                            Path.GetFileName(modePath).Split(NativeUtils.Underscore).First(),
                            true
                        );
                        AddAnimeForModeType(modePath, mode, type);
                    }
                }
                else
                {
                    AddAnimeForModeType(dir, ModeType.Nomal, type);
                }
            }
        }
    }

    /// <summary>
    /// 添加动画到不同模式
    /// </summary>
    /// <param name="path">路径</param>
    /// <param name="modeType">模式类型</param>
    /// <param name="animeType">动画类型</param>
    private void AddAnimeForModeType(string path, ModeType modeType, GraphInfo.AnimatType animeType)
    {
        if (modeType is ModeType.Happy)
        {
            AddAnime(HappyAnimes, path, animeType);
        }
        else if (modeType is ModeType.Nomal)
        {
            AddAnime(NomalAnimes, path, animeType);
        }
        else if (modeType is ModeType.PoorCondition)
        {
            AddAnime(PoorConditionAnimes, path, animeType);
        }
        else if (modeType is ModeType.Ill)
        {
            AddAnime(IllAnimes, path, animeType);
        }
    }

    private static GraphInfo.AnimatType GetAnimatType(char c)
    {
        return c switch
        {
            'A' => GraphInfo.AnimatType.A_Start,
            'B' => GraphInfo.AnimatType.B_Loop,
            'C' => GraphInfo.AnimatType.C_End,
            _ => GraphInfo.AnimatType.Single,
        };
    }

    /// <summary>
    /// 添加动画至动画列表
    /// </summary>
    /// <param name="collection">动画列表</param>
    /// <param name="path">路径</param>
    /// <param name="animatType">动画类型</param>
    private static void AddAnime(
        ObservableList<AnimeModel> collection,
        string path,
        GraphInfo.AnimatType animatType = AnimatType.Single
    )
    {
        if (Directory.EnumerateFiles(path).Any())
        {
            // 如果没有文件夹 则载入全部文件
            var animeModel = new AnimeModel(path) { AnimeType = animatType };
            collection.Add(animeModel);
        }
        else
        {
            // 否则遍历文件夹
            foreach (var imagesDir in Directory.EnumerateDirectories(path))
            {
                var animeModel = new AnimeModel(imagesDir) { AnimeType = animatType };
                collection.Add(animeModel);
            }
        }
    }
    #endregion
    #region Save
    /// <summary>
    /// 保存至指定路径
    /// </summary>
    /// <param name="path">路径</param>
    /// <param name="onImageSaved">图片保存完成回调</param>
    public void Save(string path, Action<ImageModel, string>? onImageSaved = null)
    {
        if (
            GraphType
            is GraphInfo.GraphType.Default
                or GraphInfo.GraphType.Shutdown
                or GraphInfo.GraphType.StartUP
                or GraphInfo.GraphType.SideHide_Left_Main
                or GraphInfo.GraphType.SideHide_Left_Rise
                or GraphInfo.GraphType.SideHide_Right_Main
                or GraphInfo.GraphType.SideHide_Right_Rise
        )
            SaveDefault(path, onImageSaved);
        else if (
            GraphType
            is GraphInfo.GraphType.Touch_Head
                or GraphInfo.GraphType.Touch_Body
                or GraphInfo.GraphType.Sleep
        )
            SaveMultiType(path, onImageSaved);
        else if (
            GraphType
            is GraphInfo.GraphType.Switch_Up
                or GraphInfo.GraphType.Switch_Down
                or GraphInfo.GraphType.Switch_Thirsty
                or GraphInfo.GraphType.Switch_Hunger
        )
            SaveSwitch(path, onImageSaved);
        else if (
            GraphType is GraphInfo.GraphType.Raised_Dynamic or GraphInfo.GraphType.Raised_Static
        )
            SaveRaised(path, onImageSaved);
        else if (GraphType is GraphInfo.GraphType.StateONE or GraphInfo.GraphType.StateTWO)
            SaveState(path, onImageSaved);
        else if (GraphType is GraphInfo.GraphType.Common)
            SaveCommon(path, onImageSaved);
        else if (GraphType.IsNamedGraph())
            SaveNamedAnime(path, onImageSaved);
    }

    /// <summary>
    /// 保存为带有名称的动画样式
    /// </summary>
    /// <param name="path">路径</param>
    void SaveNamedAnime(string path, Action<ImageModel, string>? onImageSaved)
    {
        var animeTypePath = Path.Combine(path, GraphType.ToString());
        Directory.CreateDirectory(animeTypePath);
        var animePath = Path.Combine(animeTypePath, Name);
        Directory.CreateDirectory(animePath);
        SaveWithModeType(animePath, onImageSaved);
    }

    /// <summary>
    /// 保存为通用样式
    /// </summary>
    /// <param name="path">路径</param>
    void SaveCommon(string path, Action<ImageModel, string>? onImageSaved)
    {
        var animePath = Path.Combine(path, Name);
        Directory.CreateDirectory(animePath);
        SaveWithModeType(animePath, onImageSaved);
    }

    /// <summary>
    /// 保存为 <see cref="GraphInfo.GraphType.StateONE"/> 或 <see cref="GraphInfo.GraphType.StateTWO"/> 样式
    /// </summary>
    /// <param name="path">路径</param>
    void SaveState(string path, Action<ImageModel, string>? onImageSaved)
    {
        var animePath = Path.Combine(path, "State");
        Directory.CreateDirectory(animePath);
        SaveMultiType(animePath, onImageSaved);
    }

    /// <summary>
    /// 保存为 <see cref="GraphInfo.GraphType.Raised_Dynamic"/> 或 <see cref="GraphInfo.GraphType.Raised_Static"/> 样式
    /// </summary>
    /// <param name="path">路径</param>
    void SaveRaised(string path, Action<ImageModel, string>? onImageSaved)
    {
        var animePath = Path.Combine(path, "Raise");
        Directory.CreateDirectory(animePath);
        if (GraphType is GraphInfo.GraphType.Raised_Dynamic)
            SaveDefault(animePath, onImageSaved);
        else if (GraphType is GraphInfo.GraphType.Raised_Static)
            SaveMultiType(animePath, onImageSaved);
    }

    /// <summary>
    /// 保存为 <see cref="GraphInfo.GraphType.Switch_Up"/> 或 <see cref="GraphInfo.GraphType.Switch_Down"/> 或 <see cref="GraphInfo.GraphType.Switch_Thirsty"/> 或 <see cref="GraphInfo.GraphType.Switch_Hunger"/>
    /// </summary>
    /// <param name="path">路径</param>
    void SaveSwitch(string path, Action<ImageModel, string>? onImageSaved)
    {
        var animePath = Path.Combine(path, "Switch");
        Directory.CreateDirectory(animePath);
        var switchName = GraphType.ToString().Split(NativeUtils.Underscore).Last();
        SaveWithAnimeType(Path.Combine(animePath, switchName), onImageSaved);
    }

    /// <summary>
    /// 保存成默认样式
    /// </summary>
    /// <param name="path"></param>
    void SaveDefault(string path, Action<ImageModel, string>? onImageSaved)
    {
        var animePath = Path.Combine(path, GraphType.ToString());
        Directory.CreateDirectory(animePath);
        SaveWithAnimeType(animePath, onImageSaved);
    }

    /// <summary>
    /// 保存成多类型样式
    /// </summary>
    /// <param name="path"></param>
    void SaveMultiType(string path, Action<ImageModel, string>? onImageSaved)
    {
        var animePath = Path.Combine(path, GraphType.ToString());
        Directory.CreateDirectory(animePath);
        SaveWithModeType(animePath, onImageSaved);
    }

    /// <summary>
    /// 保存为 Happy/A/0 的路径样式
    /// </summary>
    /// <param name="path"></param>
    void SaveWithModeType(string path, Action<ImageModel, string>? onImageSaved)
    {
        if (HappyAnimes.Count > 0)
        {
            var modePath = Path.Combine(path, nameof(ModeType.Happy));
            SaveAnimes(modePath, HappyAnimes, onImageSaved);
        }
        if (NomalAnimes.Count > 0)
        {
            var modePath = Path.Combine(path, nameof(ModeType.Nomal));
            SaveAnimes(modePath, NomalAnimes, onImageSaved);
        }
        if (PoorConditionAnimes.Count > 0)
        {
            var modePath = Path.Combine(path, nameof(ModeType.PoorCondition));
            SaveAnimes(modePath, PoorConditionAnimes, onImageSaved);
        }
        if (IllAnimes.Count > 0)
        {
            var modePath = Path.Combine(path, nameof(ModeType.Ill));
            SaveAnimes(modePath, IllAnimes, onImageSaved);
        }

        static void SaveAnimes(
            string animePath,
            ObservableList<AnimeModel> animes,
            Action<ImageModel, string>? onImageSaved
        )
        {
            Directory.CreateDirectory(animePath);
            var countA = 0;
            var countB = 0;
            var countC = 0;
            foreach (var anime in animes)
            {
                if (anime.AnimeType is GraphInfo.AnimatType.A_Start)
                {
                    var animatTypePath = Path.Combine(animePath, "A");
                    Directory.CreateDirectory(animatTypePath);
                    SaveImages(
                        Path.Combine(animatTypePath, countA.ToString()),
                        anime,
                        onImageSaved
                    );
                    countA++;
                }
                else if (anime.AnimeType is GraphInfo.AnimatType.B_Loop)
                {
                    var animatTypePath = Path.Combine(animePath, "B");
                    Directory.CreateDirectory(animatTypePath);
                    SaveImages(
                        Path.Combine(animatTypePath, countB.ToString()),
                        anime,
                        onImageSaved
                    );
                    countB++;
                }
                else if (anime.AnimeType is GraphInfo.AnimatType.C_End)
                {
                    var animatTypePath = Path.Combine(animePath, "C");
                    Directory.CreateDirectory(animatTypePath);
                    SaveImages(
                        Path.Combine(animatTypePath, countC.ToString()),
                        anime,
                        onImageSaved
                    );
                    countC++;
                }
            }
        }
    }

    /// <summary>
    /// 保存为 Happy/0 的路径样式
    /// </summary>
    /// <param name="animePath"></param>
    void SaveWithAnimeType(string animePath, Action<ImageModel, string>? onImageSaved)
    {
        if (HappyAnimes.Count > 0)
        {
            var modePath = Path.Combine(animePath, nameof(ModeType.Happy));
            SaveAnimes(modePath, HappyAnimes, onImageSaved);
        }
        if (NomalAnimes.Count > 0)
        {
            var modePath = Path.Combine(animePath, nameof(ModeType.Nomal));
            SaveAnimes(modePath, NomalAnimes, onImageSaved);
        }
        if (PoorConditionAnimes.Count > 0)
        {
            var modePath = Path.Combine(animePath, nameof(ModeType.PoorCondition));
            SaveAnimes(modePath, PoorConditionAnimes, onImageSaved);
        }
        if (IllAnimes.Count > 0)
        {
            var modePath = Path.Combine(animePath, nameof(ModeType.Ill));
            SaveAnimes(modePath, IllAnimes, onImageSaved);
        }
        static void SaveAnimes(
            string animePath,
            ObservableList<AnimeModel> animes,
            Action<ImageModel, string>? onImageSaved
        )
        {
            Directory.CreateDirectory(animePath);
            foreach ((var anime, var index) in animes.WithIndex())
                SaveImages(Path.Combine(animePath, index.ToString()), anime, onImageSaved);
        }
    }

    /// <summary>
    /// 保存图片
    /// </summary>
    /// <param name="imagesPath"></param>
    /// <param name="model"></param>
    /// <param name="onImageSaved"></param>
    static void SaveImages(
        string imagesPath,
        AnimeModel model,
        Action<ImageModel, string>? onImageSaved
    )
    {
        Directory.CreateDirectory(imagesPath);
        foreach (var (image, index) in model.Images.WithIndex())
        {
            var path = Path.Combine(imagesPath, $"{model.ID}_{index:000}_{image.Duration}.png");
            if (image.Image is not null)
            {
                image.Image.SaveToPng(path);
                onImageSaved?.Invoke(image, path);
            }
            else if (!string.IsNullOrWhiteSpace(image.ImageFile) && File.Exists(image.ImageFile))
            {
                File.Copy(image.ImageFile, path, true);
                onImageSaved?.Invoke(image, path);
            }
        }
    }
    #endregion

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var anime in HappyAnimes)
            anime.Dispose();
        HappyAnimes.Clear();
        foreach (var anime in NomalAnimes)
            anime.Dispose();
        NomalAnimes.Clear();
        foreach (var anime in PoorConditionAnimes)
            anime.Dispose();
        PoorConditionAnimes.Clear();
        foreach (var anime in IllAnimes)
            anime.Dispose();
        IllAnimes.Clear();
    }
}
