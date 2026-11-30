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
    public required string ChooseMusic { get; init; }
    public required string NoMusic { get; init; }
    public required string RemoveMusic { get; init; }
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
        ChooseMusic = "Choose music",
        NoMusic = "No music",
        RemoveMusic = "Remove music",
        VideoName = "Video file name",
        VideoNameHint = "e.g. Skywave promo",
        Preview = "Preview",
        Play = "▶  Play",
        Stop = "■  Stop",
        Focus = "Focus area",
        FocusTitle = "Focus area",
        FocusHelp = "Drag over the part of the screenshot that matters. The video shows the whole screenshot first and then zooms into that part.",
        FocusOk = "Save",
        FocusClear = "No focus",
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

        SectionScenes = "Scenes",
        AddImages = "Add screenshots",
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
        ChooseMusic = "Elegir música",
        NoMusic = "Sin música",
        RemoveMusic = "Quitar música",
        VideoName = "Nombre del vídeo",
        VideoNameHint = "p. ej. Skywave promo",
        Preview = "Vista previa",
        Play = "▶  Reproducir",
        Stop = "■  Parar",
        Focus = "Zona de enfoque",
        FocusTitle = "Zona de enfoque",
        FocusHelp = "Arrastra sobre la parte importante de la captura. El vídeo muestra primero la captura entera y luego hace zoom a esa parte.",
        FocusOk = "Guardar",
        FocusClear = "Sin enfoque",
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

        SectionScenes = "Escenas",
        AddImages = "Añadir capturas",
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
