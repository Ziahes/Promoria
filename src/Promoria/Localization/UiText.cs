namespace Promoria.Localization;

/// <summary>
/// All interface texts for one language. Switching language swaps the whole instance.
/// </summary>
public sealed class UiText
{
    public required string Code { get; init; }
    public required string LanguageName { get; init; }

    public required string New { get; init; }
    public required string Open { get; init; }
    public required string Save { get; init; }
    public required string Export { get; init; }
    public required string Cancel { get; init; }
    public required string Language { get; init; }

    public required string SectionApp { get; init; }
    public required string AppName { get; init; }
    public required string AppNameHint { get; init; }
    public required string Logo { get; init; }
    public required string ChooseLogo { get; init; }
    public required string AccentColor { get; init; }
    public required string Music { get; init; }
    public required string TemplateLabel { get; init; }
    public required string TemplateApply { get; init; }
    public required string TemplateSave { get; init; }
    public required string TemplateDelete { get; init; }
    public required string NoTemplates { get; init; }
    public required string TemplateHelp { get; init; }
    public required string TemplateSavedFormat { get; init; }
    public required string TemplateAppliedFormat { get; init; }
    public required string TemplateSaveFailedFormat { get; init; }
    public required string Volume { get; init; }
    public required string ChooseMusic { get; init; }
    public required string NoMusic { get; init; }
    public required string RemoveMusic { get; init; }
    public required string MusicGenerated { get; init; }
    public required string MusicOwnFile { get; init; }
    public required string MusicStyleLabel { get; init; }
    public required string MusicChill { get; init; }
    public required string MusicEnergy { get; init; }
    public required string MusicTech { get; init; }
    public required string MusicEpic { get; init; }
    public required string NewMusicVariation { get; init; }
    public required string MusicGeneratedHelp { get; init; }
    public required string ComposingMusic { get; init; }
    public required string VideoName { get; init; }
    public required string VideoNameHint { get; init; }
    public required string Preview { get; init; }
    public required string Play { get; init; }
    public required string Stop { get; init; }
    public required string Focus { get; init; }
    public required string FocusTitle { get; init; }
    public required string FocusHelp { get; init; }
    public required string FocusOk { get; init; }
    public required string FocusClear { get; init; }
    public required string ExportSection { get; init; }
    public required string UseGraphicsCard { get; init; }
    public required string GpuChecking { get; init; }
    public required string GpuDetectedFormat { get; init; }
    public required string GpuNone { get; init; }
    public required string GpuFallback { get; init; }
    public required string TargetLength { get; init; }
    public required string FitLength { get; init; }
    public required string FitLengthHelp { get; init; }
    public required string FitDoneFormat { get; init; }
    public required string FitTooShortFormat { get; init; }
    public required string FillFromGitHub { get; init; }
    public required string GitHubHelp { get; init; }
    public required string GitHubReading { get; init; }
    public required string GitHubDoneFormat { get; init; }
    public required string GitHubDoneNoLogoFormat { get; init; }
    public required string GitHubNotFound { get; init; }
    public required string GitHubFailedFormat { get; init; }
    public required string GitHubNeedLink { get; init; }
    public required string ReviewTitle { get; init; }
    public required string ReviewIntro { get; init; }
    public required string ReviewBack { get; init; }
    public required string ReviewExportAnyway { get; init; }
    public required string ReviewNoTextFormat { get; init; }
    public required string ReviewTooMuchTextFormat { get; init; }
    public required string ReviewBlurryFormat { get; init; }
    public required string ReviewTooLongFormat { get; init; }
    public required string ReviewNoName { get; init; }
    public required string ReviewNoLogo { get; init; }
    public required string ReviewNoLink { get; init; }
    public required string CropTitle { get; init; }
    public required string CropHelp { get; init; }
    public required string CropOk { get; init; }
    public required string CropFailedFormat { get; init; }
    public required string Duplicate { get; init; }
    public required string ImageOrClipFileType { get; init; }
    public required string ClipFileType { get; init; }
    public required string RecordingClip { get; init; }
    public required string UndoTip { get; init; }
    public required string RedoTip { get; init; }
    public required string IntroToggle { get; init; }
    public required string IntroHelp { get; init; }
    public required string BackgroundLabel { get; init; }
    public required string BackgroundStill { get; init; }
    public required string BackgroundFlow { get; init; }
    public required string BackgroundParticles { get; init; }
    public required string BackgroundLights { get; init; }
    public required string FpsLabel { get; init; }
    public required string Fps30 { get; init; }
    public required string Fps60 { get; init; }
    public required string TextAnimation { get; init; }
    public required string AnimationRise { get; init; }
    public required string AnimationTypewriter { get; init; }
    public required string AnimationWords { get; init; }
    public required string AnimationSlide { get; init; }
    public required string AnimationBounce { get; init; }
    public required string FocusRemoveLast { get; init; }
    public required string SectionAi { get; init; }
    public required string Description { get; init; }
    public required string DescriptionHint { get; init; }
    public required string VideoLanguage { get; init; }
    public required string ModelMissing { get; init; }
    public required string ModelReady { get; init; }
    public required string DownloadModel { get; init; }
    public required string GenerateTexts { get; init; }
    public required string NoteHint { get; init; }
    public required string DownloadingFormat { get; init; }
    public required string DownloadDone { get; init; }
    public required string DownloadFailedFormat { get; init; }
    public required string Writing { get; init; }
    public required string WriteDone { get; init; }
    public required string AiBadAnswer { get; init; }
    public required string AiFailedFormat { get; init; }
    public required string NeedScenesForAi { get; init; }
    public required string Canceled { get; init; }
    public required string Settings { get; init; }
    public required string AiEngine { get; init; }
    public required string ApiKey { get; init; }
    public required string ApiKeyHint { get; init; }
    public required string ApiModel { get; init; }
    public required string GetKey { get; init; }
    public required string CloudNoteFormat { get; init; }
    public required string LocalNote { get; init; }
    public required string Close { get; init; }
    public required string UsingCloudFormat { get; init; }
    public required string NeedApiKey { get; init; }
    public required string CaptureWindow { get; init; }
    public required string CaptureHelpFormat { get; init; }
    public required string Capture { get; init; }
    public required string Refresh { get; init; }
    public required string CaptureFailed { get; init; }
    public required string SectionVideo { get; init; }
    public required string Format { get; init; }
    public required string FormatVertical { get; init; }
    public required string FormatSquare { get; init; }
    public required string FormatWide { get; init; }
    public required string Link { get; init; }
    public required string LinkHint { get; init; }
    public required string AddOutro { get; init; }
    public required string OutroLabel { get; init; }
    public required string Style { get; init; }
    public required string StyleModern { get; init; }
    public required string StyleMinimal { get; init; }
    public required string StyleNeon { get; init; }
    public required string StyleGradient { get; init; }
    public required string Transition { get; init; }
    public required string TransitionFade { get; init; }
    public required string TransitionSlide { get; init; }
    public required string TransitionZoom { get; init; }
    public required string TransitionCut { get; init; }
    public required string UnsavedTitle { get; init; }
    public required string UnsavedMessage { get; init; }
    public required string DontSave { get; init; }
    public required string DragToReorder { get; init; }
    public required string About { get; init; }
    public required string CheckUpdates { get; init; }
    public required string CheckingUpdates { get; init; }
    public required string UpToDate { get; init; }
    public required string UpdateAvailableFormat { get; init; }
    public required string UpdateCheckFailed { get; init; }
    public required string UpdateToFormat { get; init; }
    public required string DownloadingUpdateFormat { get; init; }
    public required string UpdateFailedFormat { get; init; }
    public required string ViewReleases { get; init; }
    public required string StartCaptureMode { get; init; }
    public required string CaptureModeTitle { get; init; }
    public required string CaptureModeHint { get; init; }
    public required string CapturedFormat { get; init; }
    public required string StopCapture { get; init; }
    public required string HotkeyBusy { get; init; }
    public required string CaptureModeDoneFormat { get; init; }
    public required string TabScene { get; init; }
    public required string TabVideo { get; init; }
    public required string TabApp { get; init; }
    public required string Add { get; init; }
    public required string NoSceneSelected { get; init; }
    public required string ChangeImage { get; init; }
    public required string Duration { get; init; }
    public required string Caption { get; init; }
    public required string NoteLabel { get; init; }
    public required string TabGeneral { get; init; }
    public required string TabAi { get; init; }
    public required string TabShortcuts { get; init; }
    public required string LanguageHelp { get; init; }
    public required string AiHelp { get; init; }
    public required string ShortcutsIntro { get; init; }
    public required string ShortcutsHelp { get; init; }
    public required string AboutDescription { get; init; }
    public required string OpenGitHub { get; init; }
    public required string SupportKofi { get; init; }
    public required string AboutCredits { get; init; }
    public required string SectionUpdates { get; init; }
    public required string VoiceOver { get; init; }
    public required string VoiceToggle { get; init; }
    public required string Voice { get; init; }
    public required string VoiceAuto { get; init; }
    public required string ListenVoice { get; init; }
    public required string VoiceHelp { get; init; }
    public required string RecordingVoice { get; init; }
    public required string VoiceDownload { get; init; }
    public required string VoiceMissing { get; init; }
    public required string VoiceDownloadingFormat { get; init; }
    public required string Effects { get; init; }
    public required string DeviceFrame { get; init; }
    public required string HighlightFocus { get; init; }
    public required string HighlightHelp { get; init; }
    public required string AnimatedCursor { get; init; }
    public required string AnimatedCursorHelp { get; init; }
    public required string PreparingVoice { get; init; }
    public required string AlsoExport { get; init; }
    public required string ExportingManyFormat { get; init; }
    public required string ExportDoneManyFormat { get; init; }

    public required string SectionScenes { get; init; }
    public required string AddImages { get; init; }
    public required string AddTextScene { get; init; }
    public required string ScenesEmpty { get; init; }
    public required string CaptionHint { get; init; }
    public required string Seconds { get; init; }
    public required string ChooseImage { get; init; }
    public required string MoveUp { get; init; }
    public required string MoveDown { get; init; }
    public required string Remove { get; init; }
    public required string SummaryFormat { get; init; }

    public required string ExportingFormat { get; init; }
    public required string ExportDoneFormat { get; init; }
    public required string OpenVideo { get; init; }
    public required string ExportCanceled { get; init; }
    public required string ExportFailedFormat { get; init; }
    public required string FfmpegMissing { get; init; }
    public required string NeedScenes { get; init; }
    public required string SavedFormat { get; init; }
    public required string OpenFailedFormat { get; init; }

    public required string ProjectFileType { get; init; }
    public required string ImageFileType { get; init; }
    public required string AudioFileType { get; init; }
    public required string VideoFileType { get; init; }

    public override string ToString() => LanguageName;

    public static UiText English { get; } = new()
    {
        Code = "en",
        LanguageName = "English",

        New = "New",
        Open = "Open",
        Save = "Save",
        Export = "Export video",
        Cancel = "Cancel",
        Language = "Language",

        SectionApp = "Your app",
        AppName = "Name",
        AppNameHint = "e.g. Skywave",
        Logo = "Logo",
        ChooseLogo = "Choose logo",
        AccentColor = "Main color",
        Music = "Music",
        TemplateLabel = "Template",
        TemplateApply = "Apply",
        TemplateSave = "Save as template",
        TemplateDelete = "Delete template",
        NoTemplates = "No templates yet",
        TemplateHelp = "Keeps the name, logo, colour, link, description, format, style, effects, music and voice, so the next video of this app starts with them.",
        TemplateSavedFormat = "Template “{0}” saved.",
        TemplateAppliedFormat = "Template “{0}” applied.",
        TemplateSaveFailedFormat = "Could not save the template: {0}",
        Volume = "Volume",
        ChooseMusic = "Choose music",
        NoMusic = "No music",
        RemoveMusic = "Remove music",
        MusicGenerated = "Composed by Promoria",
        MusicOwnFile = "My own file",
        MusicStyleLabel = "Music style",
        MusicChill = "Chill",
        MusicEnergy = "Energy",
        MusicTech = "Tech",
        MusicEpic = "Epic",
        NewMusicVariation = "🎲 Another variation",
        MusicGeneratedHelp = "Made to fit this video: every scene change lands on the beat.",
        ComposingMusic = "Composing the music…",
        VideoName = "Video file name",
        VideoNameHint = "e.g. Skywave promo",
        Preview = "Preview",
        Play = "▶  Play",
        Stop = "■  Stop",
        Focus = "Focus area",
        FocusTitle = "Focus area",
        FocusHelp = "Drag over the parts of the screenshot that matter, up to three. The video shows the whole screenshot first, zooms into area 1 and then travels to the next ones in order.",
        FocusOk = "Save",
        FocusClear = "No focus",
        ExportSection = "Export",
        UseGraphicsCard = "Use the graphics card to export (faster)",
        GpuChecking = "Checking the graphics card…",
        GpuDetectedFormat = "Found: {0}. If it fails with a video, the processor takes over by itself.",
        GpuNone = "No graphics card that can export was found: the processor is used.",
        GpuFallback = "The graphics card could not export this video: exporting with the processor…",
        TargetLength = "Total length",
        FitLength = "Fit",
        FitLengthHelp = "Shares this length between the scenes, giving each the time to read its text and to zoom. With voice, scenes still get longer if the voice needs it.",
        FitDoneFormat = "Scenes fitted to {0} s.",
        FitTooShortFormat = "It does not fit in {0} s: reading the texts needs at least {1} s. Each scene was set to its minimum.",
        FillFromGitHub = "Fill in from GitHub",
        GitHubHelp = "Paste your repository's address in Link and Promoria fills in the name, description and logo.",
        GitHubReading = "Reading the repository…",
        GitHubDoneFormat = "Filled in from {0}.",
        GitHubDoneNoLogoFormat = "Filled in from {0}. No logo was found in the repository: choose one yourself.",
        GitHubNotFound = "That repository was not found. Is it public?",
        GitHubFailedFormat = "Could not read GitHub: {0}",
        GitHubNeedLink = "First paste the address of a GitHub repository in Link.",
        ReviewTitle = "Before exporting",
        ReviewIntro = "Promoria found a few things you may want to fix:",
        ReviewBack = "Keep editing",
        ReviewExportAnyway = "Export anyway",
        ReviewNoTextFormat = "Scenes without text: {0}.",
        ReviewTooMuchTextFormat = "Scene {0}: too much text to read in {1} s. Give it more time or shorten it.",
        ReviewBlurryFormat = "Scene {0}: the screenshot is small for how big it is shown and will look blurry. Use a larger capture or a larger focus area.",
        ReviewTooLongFormat = "The video lasts {0} s: on YouTube, vertical and square videos longer than 3 minutes are not shown as Shorts.",
        ReviewNoName = "The app has no name (App tab).",
        ReviewNoLogo = "There is no logo: with your app's logo the video looks more professional (App tab).",
        ReviewNoLink = "The closing scene has no link: add where to get the app (App tab).",
        CropTitle = "Crop screenshot",
        CropHelp = "Drag over the part of the screenshot you want to keep. Promoria saves it as a new image; the original file is not changed.",
        CropOk = "Crop",
        CropFailedFormat = "Could not crop the screenshot: {0}",
        Duplicate = "Duplicate (Ctrl+D)",
        ImageOrClipFileType = "Screenshots and clips",
        ClipFileType = "Video clips",
        RecordingClip = "Recording a clip… Press Ctrl+Alt+R again to stop (60 s at most).",
        UndoTip = "Undo (Ctrl+Z)",
        RedoTip = "Redo (Ctrl+Y)",
        IntroToggle = "Opening with logo",
        IntroHelp = "The video starts with your logo and the app name, animated, for 2 seconds.",
        BackgroundLabel = "Background",
        BackgroundStill = "Still",
        BackgroundFlow = "Flowing colour",
        BackgroundParticles = "Particles",
        BackgroundLights = "Lights",
        FpsLabel = "Frame rate",
        Fps30 = "30 fps",
        Fps60 = "60 fps (smoother, takes longer to export)",
        TextAnimation = "Text animation",
        AnimationRise = "Rise",
        AnimationTypewriter = "Typewriter",
        AnimationWords = "Word by word",
        AnimationSlide = "Slide in",
        AnimationBounce = "Bounce",
        FocusRemoveLast = "Remove last",
        SectionAi = "Texts with AI",
        Description = "What does your app do?",
        DescriptionHint = "e.g. Internet radio with thousands of stations, free and without ads. Download it on GitHub.",
        VideoLanguage = "Video language",
        ModelMissing = "The AI model is downloaded only once (2.5 GB). After that it works offline.",
        ModelReady = "AI model ready. It runs on your PC, offline.",
        DownloadModel = "Download AI model",
        GenerateTexts = "✨  Write texts with AI",
        NoteHint = "What does this screen show? (for the AI)",
        DownloadingFormat = "Downloading AI model… {0:0}%",
        DownloadDone = "AI model ready.",
        DownloadFailedFormat = "The AI model could not be downloaded: {0}",
        Writing = "The AI is writing the texts… this can take a little while.",
        WriteDone = "Texts ready. You can edit any of them.",
        AiBadAnswer = "The AI's answer could not be read. Try again.",
        AiFailedFormat = "The AI could not write the texts: {0}",
        NeedScenesForAi = "Add at least one screenshot so the AI knows what to write about.",
        Canceled = "Canceled.",
        Settings = "Settings",
        AiEngine = "Who writes the texts",
        ApiKey = "API key",
        ApiKeyHint = "Paste your key here",
        ApiModel = "Model",
        GetKey = "Get a key",
        CloudNoteFormat = "Your screenshots and texts are sent to {0} to write the video, and it is billed to your account. The key is stored encrypted on this PC.",
        LocalNote = "The AI runs on your PC, offline and free. It only reads your notes, not the screenshots.",
        Close = "Close",
        UsingCloudFormat = "{0} writes the texts and looks at your screenshots. You can change it in Settings.",
        NeedApiKey = "Add your API key in Settings to write texts with {0}.",
        CaptureWindow = "Capture window",
        CaptureHelpFormat = "Choose your app's window. It is captured as it is now, even if other windows are on top, and saved in {0}.",
        Capture = "Capture",
        Refresh = "Refresh",
        CaptureFailed = "That window could not be captured. Try another one or take a screenshot yourself.",
        SectionVideo = "Video",
        Format = "Format",
        FormatVertical = "Vertical 9:16 · TikTok, Reels, Shorts",
        FormatSquare = "Square 1:1 · Instagram",
        FormatWide = "Horizontal 16:9 · YouTube",
        Link = "Download link",
        LinkHint = "e.g. github.com/Ziahes/Skywave",
        AddOutro = "Add closing scene",
        OutroLabel = "Closing scene",
        Style = "Style",
        StyleModern = "Modern",
        StyleMinimal = "Minimal light",
        StyleNeon = "Neon",
        StyleGradient = "Gradient",
        Transition = "Transition",
        TransitionFade = "Fade",
        TransitionSlide = "Slide",
        TransitionZoom = "Zoom",
        TransitionCut = "Cut",
        UnsavedTitle = "Unsaved changes",
        UnsavedMessage = "Do you want to save the changes to this project?",
        DontSave = "Don't save",
        DragToReorder = "Drag to reorder",
        About = "About",
        CheckUpdates = "Check for updates",
        CheckingUpdates = "Checking for updates…",
        UpToDate = "You have the latest version.",
        UpdateAvailableFormat = "Promoria {0} is available.",
        UpdateCheckFailed = "Could not check for updates.",
        UpdateToFormat = "Update to {0}",
        DownloadingUpdateFormat = "Downloading update… {0:0}%",
        UpdateFailedFormat = "The update failed: {0}",
        ViewReleases = "View releases",
        StartCaptureMode = "Capture mode (Ctrl+Alt+P)",
        CaptureModeTitle = "Capture mode",
        CaptureModeHint = "In your app, press Ctrl+Alt+P to capture the window in front, or Ctrl+Alt+R to record a clip of it.",
        CapturedFormat = "Added: {0}. Ctrl+Alt+P for a screenshot, Ctrl+Alt+R for a clip.",
        StopCapture = "Stop",
        HotkeyBusy = "Another app is already using Ctrl+Alt+P. Close it and try again.",
        CaptureModeDoneFormat = "Capture mode finished: {0} scenes added.",
        TabScene = "Scene",
        TabVideo = "Video",
        TabApp = "App",
        Add = "+  Add",
        NoSceneSelected = "Select a scene on the left to edit it.",
        ChangeImage = "Change image",
        Duration = "Duration (seconds)",
        Caption = "Text on screen",
        NoteLabel = "Note for the AI",
        TabGeneral = "General",
        TabAi = "AI",
        TabShortcuts = "Shortcuts",
        LanguageHelp = "Language of Promoria's menus and buttons. The language of each video is chosen in its App tab.",
        AiHelp = "Who writes the texts of your videos.",
        ShortcutsIntro = "Keyboard shortcuts to work faster.",
        ShortcutsHelp = "Ctrl + N\tNew project\nCtrl + O\tOpen project\nCtrl + S\tSave project\nCtrl + E\tExport video\nCtrl + Z\tUndo\nCtrl + Y\tRedo\nCtrl + D\tDuplicate the selected scene\nCtrl + Alt + P\tCapture the window in front (capture mode, works in any app)\nCtrl + Alt + R\tRecord a clip of the window in front (capture mode)",
        AboutDescription = "Turn screenshots of your app into promo videos for TikTok, Reels, Shorts and YouTube, with the texts written by AI.",
        OpenGitHub = "GitHub",
        SupportKofi = "Support on Ko-fi",
        AboutCredits = "Made by Ziahes · Video with FFmpeg · Local AI with LLamaSharp and Qwen3",
        SectionUpdates = "Updates",
        VoiceOver = "Voice",
        VoiceToggle = "Read the texts aloud",
        Voice = "Voice",
        VoiceAuto = "Automatic (video language)",
        ListenVoice = "Listen",
        VoiceHelp = "Natural voices that run on your PC. The Gemini ones use your Gemini key. If a text takes longer to say than its scene lasts, that scene gets longer in the exported video.",
        RecordingVoice = "Recording the voice…",
        VoiceDownload = "Download voices (320 MB)",
        VoiceMissing = "The natural voices are downloaded once (320 MB). After that they work offline.",
        VoiceDownloadingFormat = "Downloading voices… {0:0}%",
        Effects = "Effects",
        DeviceFrame = "Laptop frame",
        HighlightFocus = "Highlight the focus area",
        HighlightHelp = "Before zooming in, a glowing frame marks the focus area of each screenshot that has one.",
        AnimatedCursor = "Animated cursor",
        AnimatedCursorHelp = "Before zooming in, a mouse pointer moves to the focus area and clicks, as if someone were using the app.",
        PreparingVoice = "Preparing the voice…",
        AlsoExport = "Also export as",
        ExportingManyFormat = "Exporting video {0} of {1}… {2:0}%",
        ExportDoneManyFormat = "{0} videos saved in {1}",

        SectionScenes = "Scenes",
        AddImages = "Add screenshots or clips",
        AddTextScene = "Add text scene",
        ScenesEmpty = "Add screenshots of your app, or drag them here: each one becomes a scene of the video.",
        CaptionHint = "Text shown on screen",
        Seconds = "seconds",
        ChooseImage = "Choose image",
        MoveUp = "Move up",
        MoveDown = "Move down",
        Remove = "Remove",
        SummaryFormat = "{0} scenes · {1:0.#} s",

        ExportingFormat = "Exporting… {0:0}%",
        ExportDoneFormat = "Video saved: {0}",
        OpenVideo = "Open video",
        ExportCanceled = "Export canceled.",
        ExportFailedFormat = "The video could not be created: {0}",
        FfmpegMissing = "FFmpeg was not found. Put ffmpeg.exe next to Promoria.exe or install it (winget install Gyan.FFmpeg).",
        NeedScenes = "Add at least one scene before exporting.",
        SavedFormat = "Project saved: {0}",
        OpenFailedFormat = "The project could not be opened: {0}",

        ProjectFileType = "Promoria project",
        ImageFileType = "Images",
        AudioFileType = "Audio",
        VideoFileType = "MP4 video",
    };

    public static UiText Spanish { get; } = new()
    {
        Code = "es",
        LanguageName = "Español",

        New = "Nuevo",
        Open = "Abrir",
        Save = "Guardar",
        Export = "Exportar vídeo",
        Cancel = "Cancelar",
        Language = "Idioma",

        SectionApp = "Tu app",
        AppName = "Nombre",
        AppNameHint = "p. ej. Skywave",
        Logo = "Logo",
        ChooseLogo = "Elegir logo",
        AccentColor = "Color principal",
        Music = "Música",
        TemplateLabel = "Plantilla",
        TemplateApply = "Aplicar",
        TemplateSave = "Guardar como plantilla",
        TemplateDelete = "Borrar plantilla",
        NoTemplates = "Aún no hay plantillas",
        TemplateHelp = "Guarda el nombre, logo, color, enlace, descripción, formato, estilo, efectos, música y voz, para que el próximo vídeo de esta app empiece con ellos.",
        TemplateSavedFormat = "Plantilla «{0}» guardada.",
        TemplateAppliedFormat = "Plantilla «{0}» aplicada.",
        TemplateSaveFailedFormat = "No se pudo guardar la plantilla: {0}",
        Volume = "Volumen",
        ChooseMusic = "Elegir música",
        NoMusic = "Sin música",
        RemoveMusic = "Quitar música",
        MusicGenerated = "Compuesta por Promoria",
        MusicOwnFile = "Mi propio archivo",
        MusicStyleLabel = "Estilo de música",
        MusicChill = "Chill",
        MusicEnergy = "Energía",
        MusicTech = "Tech",
        MusicEpic = "Épico",
        NewMusicVariation = "🎲 Otra variación",
        MusicGeneratedHelp = "Hecha a medida de este vídeo: cada cambio de escena cae a ritmo.",
        ComposingMusic = "Componiendo la música…",
        VideoName = "Nombre del vídeo",
        VideoNameHint = "p. ej. Skywave promo",
        Preview = "Vista previa",
        Play = "▶  Reproducir",
        Stop = "■  Parar",
        Focus = "Zona de enfoque",
        FocusTitle = "Zona de enfoque",
        FocusHelp = "Arrastra sobre las partes importantes de la captura, hasta tres. El vídeo muestra primero la captura entera, hace zoom a la zona 1 y luego viaja a las siguientes en orden.",
        FocusOk = "Guardar",
        FocusClear = "Sin enfoque",
        ExportSection = "Exportación",
        UseGraphicsCard = "Usar la tarjeta gráfica para exportar (más rápido)",
        GpuChecking = "Comprobando la tarjeta gráfica…",
        GpuDetectedFormat = "Detectada: {0}. Si falla con algún vídeo, el procesador se encarga solo.",
        GpuNone = "No se ha encontrado una tarjeta gráfica que pueda exportar: se usará el procesador.",
        GpuFallback = "La tarjeta gráfica no pudo exportar este vídeo: exportando con el procesador…",
        TargetLength = "Duración total",
        FitLength = "Ajustar",
        FitLengthHelp = "Reparte esta duración entre las escenas, dando a cada una el tiempo de leer su texto y de hacer zoom. Con voz, las escenas se alargan igualmente si la voz lo necesita.",
        FitDoneFormat = "Escenas ajustadas a {0} s.",
        FitTooShortFormat = "No cabe en {0} s: para leer los textos hacen falta al menos {1} s. Cada escena se ha puesto en su mínimo.",
        FillFromGitHub = "Rellenar desde GitHub",
        GitHubHelp = "Pega la dirección de tu repositorio en Enlace y Promoria rellena el nombre, la descripción y el logo.",
        GitHubReading = "Leyendo el repositorio…",
        GitHubDoneFormat = "Datos traídos de {0}.",
        GitHubDoneNoLogoFormat = "Datos traídos de {0}. No encontré un logo en el repositorio: elígelo tú.",
        GitHubNotFound = "No se encontró ese repositorio. ¿Es público?",
        GitHubFailedFormat = "No se pudo leer GitHub: {0}",
        GitHubNeedLink = "Primero pega en Enlace la dirección de un repositorio de GitHub.",
        ReviewTitle = "Antes de exportar",
        ReviewIntro = "Promoria ha encontrado algunas cosas que quizás quieras arreglar:",
        ReviewBack = "Seguir editando",
        ReviewExportAnyway = "Exportar igualmente",
        ReviewNoTextFormat = "Escenas sin texto: {0}.",
        ReviewTooMuchTextFormat = "Escena {0}: demasiado texto para leerlo en {1} s. Dale más tiempo o acórtalo.",
        ReviewBlurryFormat = "Escena {0}: la captura es pequeña para lo grande que se muestra y se verá borrosa. Usa una captura más grande o una zona de enfoque más amplia.",
        ReviewTooLongFormat = "El vídeo dura {0} s: en YouTube, los vídeos verticales y cuadrados de más de 3 minutos no se muestran como Shorts.",
        ReviewNoName = "La app no tiene nombre (pestaña App).",
        ReviewNoLogo = "No hay logo: con el logo de tu app el vídeo se ve más profesional (pestaña App).",
        ReviewNoLink = "La escena final no tiene enlace: añade dónde conseguir la app (pestaña App).",
        CropTitle = "Recortar captura",
        CropHelp = "Arrastra sobre la parte de la captura que quieres conservar. Promoria la guarda como una imagen nueva; el archivo original no cambia.",
        CropOk = "Recortar",
        CropFailedFormat = "No se pudo recortar la captura: {0}",
        Duplicate = "Duplicar (Ctrl+D)",
        ImageOrClipFileType = "Capturas y clips",
        ClipFileType = "Clips de vídeo",
        RecordingClip = "Grabando un clip… Pulsa Ctrl+Alt+R otra vez para parar (60 s como máximo).",
        UndoTip = "Deshacer (Ctrl+Z)",
        RedoTip = "Rehacer (Ctrl+Y)",
        IntroToggle = "Apertura con logo",
        IntroHelp = "El vídeo empieza con tu logo y el nombre de la app, animados, durante 2 segundos.",
        BackgroundLabel = "Fondo",
        BackgroundStill = "Fijo",
        BackgroundFlow = "Degradado que fluye",
        BackgroundParticles = "Partículas",
        BackgroundLights = "Luces",
        FpsLabel = "Fotogramas por segundo",
        Fps30 = "30 fps",
        Fps60 = "60 fps (más fluido, tarda más en exportar)",
        TextAnimation = "Animación del texto",
        AnimationRise = "Subir",
        AnimationTypewriter = "Máquina de escribir",
        AnimationWords = "Palabra a palabra",
        AnimationSlide = "Deslizar",
        AnimationBounce = "Rebote",
        FocusRemoveLast = "Quitar la última",
        SectionAi = "Textos con IA",
        Description = "¿Qué hace tu app?",
        DescriptionHint = "p. ej. Radio por internet con miles de emisoras, gratis y sin anuncios. Descárgala en GitHub.",
        VideoLanguage = "Idioma del vídeo",
        ModelMissing = "El modelo de IA se descarga una sola vez (2,5 GB). Después funciona sin internet.",
        ModelReady = "Modelo de IA listo. Funciona en tu PC, sin internet.",
        DownloadModel = "Descargar modelo de IA",
        GenerateTexts = "✨  Escribir textos con IA",
        NoteHint = "¿Qué se ve en esta pantalla? (para la IA)",
        DownloadingFormat = "Descargando modelo de IA… {0:0} %",
        DownloadDone = "Modelo de IA listo.",
        DownloadFailedFormat = "No se pudo descargar el modelo de IA: {0}",
        Writing = "La IA está escribiendo los textos… puede tardar un poco.",
        WriteDone = "Textos listos. Puedes editar cualquiera.",
        AiBadAnswer = "No se pudo leer la respuesta de la IA. Prueba otra vez.",
        AiFailedFormat = "La IA no pudo escribir los textos: {0}",
        NeedScenesForAi = "Añade al menos una captura para que la IA sepa de qué escribir.",
        Canceled = "Cancelado.",
        Settings = "Ajustes",
        AiEngine = "Quién escribe los textos",
        ApiKey = "Clave de API",
        ApiKeyHint = "Pega aquí tu clave",
        ApiModel = "Modelo",
        GetKey = "Conseguir una clave",
        CloudNoteFormat = "Tus capturas y textos se envían a {0} para escribir el vídeo, y se cobra en tu cuenta. La clave se guarda cifrada en este PC.",
        LocalNote = "La IA funciona en tu PC, sin internet y gratis. Solo lee tus notas, no las capturas.",
        Close = "Cerrar",
        UsingCloudFormat = "{0} escribe los textos y mira tus capturas. Puedes cambiarlo en Ajustes.",
        NeedApiKey = "Añade tu clave de API en Ajustes para escribir los textos con {0}.",
        CaptureWindow = "Capturar ventana",
        CaptureHelpFormat = "Elige la ventana de tu app. Se captura tal como está ahora, aunque haya otras ventanas encima, y se guarda en {0}.",
        Capture = "Capturar",
        Refresh = "Actualizar",
        CaptureFailed = "No se pudo capturar esa ventana. Prueba con otra o haz la captura tú.",
        SectionVideo = "Vídeo",
        Format = "Formato",
        FormatVertical = "Vertical 9:16 · TikTok, Reels, Shorts",
        FormatSquare = "Cuadrado 1:1 · Instagram",
        FormatWide = "Horizontal 16:9 · YouTube",
        Link = "Enlace de descarga",
        LinkHint = "p. ej. github.com/Ziahes/Skywave",
        AddOutro = "Añadir escena final",
        OutroLabel = "Escena final",
        Style = "Estilo",
        StyleModern = "Moderno",
        StyleMinimal = "Minimal claro",
        StyleNeon = "Neón",
        StyleGradient = "Degradado",
        Transition = "Transición",
        TransitionFade = "Fundido",
        TransitionSlide = "Deslizar",
        TransitionZoom = "Zoom",
        TransitionCut = "Corte",
        UnsavedTitle = "Cambios sin guardar",
        UnsavedMessage = "¿Quieres guardar los cambios de este proyecto?",
        DontSave = "No guardar",
        DragToReorder = "Arrastra para reordenar",
        About = "Acerca de",
        CheckUpdates = "Buscar actualizaciones",
        CheckingUpdates = "Buscando actualizaciones…",
        UpToDate = "Tienes la última versión.",
        UpdateAvailableFormat = "Ya está disponible Promoria {0}.",
        UpdateCheckFailed = "No se pudo comprobar si hay actualizaciones.",
        UpdateToFormat = "Actualizar a la {0}",
        DownloadingUpdateFormat = "Descargando actualización… {0:0} %",
        UpdateFailedFormat = "La actualización falló: {0}",
        ViewReleases = "Ver versiones",
        StartCaptureMode = "Modo captura (Ctrl+Alt+P)",
        CaptureModeTitle = "Modo captura",
        CaptureModeHint = "En tu app, pulsa Ctrl+Alt+P para capturar la ventana que tengas delante, o Ctrl+Alt+R para grabar un clip de ella.",
        CapturedFormat = "Añadidas: {0}. Ctrl+Alt+P para una captura, Ctrl+Alt+R para un clip.",
        StopCapture = "Detener",
        HotkeyBusy = "Otra app ya usa Ctrl+Alt+P. Ciérrala y prueba otra vez.",
        CaptureModeDoneFormat = "Modo captura terminado: {0} escenas añadidas.",
        TabScene = "Escena",
        TabVideo = "Vídeo",
        TabApp = "App",
        Add = "+  Añadir",
        NoSceneSelected = "Selecciona una escena a la izquierda para editarla.",
        ChangeImage = "Cambiar imagen",
        Duration = "Duración (segundos)",
        Caption = "Texto en pantalla",
        NoteLabel = "Nota para la IA",
        TabGeneral = "General",
        TabAi = "IA",
        TabShortcuts = "Atajos",
        LanguageHelp = "Idioma de los menús y botones de Promoria. El idioma de cada vídeo se elige en su pestaña App.",
        AiHelp = "Quién escribe los textos de tus vídeos.",
        ShortcutsIntro = "Atajos de teclado para trabajar más rápido.",
        ShortcutsHelp = "Ctrl + N\tNuevo proyecto\nCtrl + O\tAbrir proyecto\nCtrl + S\tGuardar proyecto\nCtrl + E\tExportar vídeo\nCtrl + Z\tDeshacer\nCtrl + Y\tRehacer\nCtrl + D\tDuplicar la escena seleccionada\nCtrl + Alt + P\tCapturar la ventana que tengas delante (modo captura, funciona en cualquier app)\nCtrl + Alt + R\tGrabar un clip de la ventana que tengas delante (modo captura)",
        AboutDescription = "Convierte capturas de tu app en vídeos promocionales para TikTok, Reels, Shorts y YouTube, con los textos escritos por IA.",
        OpenGitHub = "GitHub",
        SupportKofi = "Apoyar en Ko-fi",
        AboutCredits = "Hecho por Ziahes · Vídeo con FFmpeg · IA local con LLamaSharp y Qwen3",
        SectionUpdates = "Actualizaciones",
        VoiceOver = "Voz",
        VoiceToggle = "Leer los textos en voz alta",
        Voice = "Voz",
        VoiceAuto = "Automática (idioma del vídeo)",
        ListenVoice = "Escuchar",
        VoiceHelp = "Voces naturales que funcionan en tu PC. Las de Gemini usan tu clave de Gemini. Si un texto tarda más en leerse de lo que dura su escena, esa escena se alarga en el vídeo exportado.",
        RecordingVoice = "Grabando la voz…",
        VoiceDownload = "Descargar voces (320 MB)",
        VoiceMissing = "Las voces naturales se descargan una sola vez (320 MB). Después funcionan sin internet.",
        VoiceDownloadingFormat = "Descargando voces… {0:0} %",
        Effects = "Efectos",
        DeviceFrame = "Marco de portátil",
        HighlightFocus = "Resaltar la zona de enfoque",
        HighlightHelp = "Antes de hacer zoom, un recuadro brillante marca la zona de enfoque en las capturas que la tengan.",
        AnimatedCursor = "Cursor animado",
        AnimatedCursorHelp = "Antes de hacer zoom, un puntero va hasta la zona de enfoque y hace clic, como si alguien usara la app.",
        PreparingVoice = "Preparando la voz…",
        AlsoExport = "Exportar también en",
        ExportingManyFormat = "Exportando vídeo {0} de {1}… {2:0} %",
        ExportDoneManyFormat = "{0} vídeos guardados en {1}",

        SectionScenes = "Escenas",
        AddImages = "Añadir capturas o clips",
        AddTextScene = "Añadir escena de texto",
        ScenesEmpty = "Añade capturas de tu app o arrástralas aquí: cada una será una escena del vídeo.",
        CaptionHint = "Texto que aparece en pantalla",
        Seconds = "segundos",
        ChooseImage = "Elegir imagen",
        MoveUp = "Subir",
        MoveDown = "Bajar",
        Remove = "Quitar",
        SummaryFormat = "{0} escenas · {1:0.#} s",

        ExportingFormat = "Exportando… {0:0} %",
        ExportDoneFormat = "Vídeo guardado: {0}",
        OpenVideo = "Abrir vídeo",
        ExportCanceled = "Exportación cancelada.",
        ExportFailedFormat = "No se pudo crear el vídeo: {0}",
        FfmpegMissing = "No se ha encontrado FFmpeg. Pon ffmpeg.exe junto a Promoria.exe o instálalo (winget install Gyan.FFmpeg).",
        NeedScenes = "Añade al menos una escena antes de exportar.",
        SavedFormat = "Proyecto guardado: {0}",
        OpenFailedFormat = "No se pudo abrir el proyecto: {0}",

        ProjectFileType = "Proyecto de Promoria",
        ImageFileType = "Imágenes",
        AudioFileType = "Audio",
        VideoFileType = "Vídeo MP4",
    };

    public static IReadOnlyList<UiText> All { get; } = [English, Spanish];

    public static UiText FromCode(string? code) =>
        All.FirstOrDefault(t => t.Code == code)
        ?? All.FirstOrDefault(t => t.Code == System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
        ?? English;
}
