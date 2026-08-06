using OpenFolder.Core.Runtime;

namespace OpenFolder.App.Presentation;

public static class UiText
{
    public static string State(RuntimeState state)
    {
        return state switch
        {
            RuntimeState.Starting => "Iniciando…",
            RuntimeState.Sharing => "Compartiendo",
            RuntimeState.Stopped => "Detenido",
            RuntimeState.NoPrivateNetwork => "Sin red local compatible",
            RuntimeState.Error => "Error",
            _ => "Estado desconocido",
        };
    }

    public static string Error(string? code)
    {
        return code switch
        {
            null => "",
            "Engine.Missing" =>
                "No se encontró el componente de servicio incluido.",
            "Engine.ChecksumMismatch" =>
                "El componente de servicio no superó la verificación de integridad.",
            "Engine.Incompatible" =>
                "La versión del componente de servicio no es compatible.",
            "Engine.ConfigRejected" =>
                "No se pudo preparar el servicio con una configuración segura.",
            "Engine.PortUnavailable" =>
                "No hay un puerto disponible en todas las redes locales seleccionadas.",
            "Engine.StartTimeout" =>
                "El servicio no respondió dentro del tiempo permitido.",
            "Engine.Exited" =>
                "El servicio se detuvo inesperadamente.",
            "Engine.FolderUnavailable" =>
                "La carpeta compartida no está disponible.",
            "Engine.OwnershipUnverified" =>
                "Ya hay un servicio de Open Folder en marcha que esta copia no " +
                "puede administrar. Suele pasar si abriste otra copia del " +
                "programa (por ejemplo la portable desde una USB) o si el " +
                "programa se cerró de golpe. Ciérralas todas o reinicia el " +
                "computador y vuelve a intentarlo.",
            "Network.NoPrivateInterface" =>
                "Conecta el computador a una red local compatible.",
            "Files.NameConflict" =>
                "Ya existe un elemento con ese nombre.",
            "Files.InvalidName" =>
                "El nombre o la ubicación no son válidos.",
            "Files.AccessDenied" =>
                "Windows no permitió completar la operación.",
            "Files.StorageFull" =>
                "No se pudo escribir el contenido en la carpeta.",
            "Files.RecycleUnavailable" =>
                "No se pudo enviar el elemento a la Papelera; no se eliminó.",
            "Files.ReparsePoint" or "Files.OutsideRoot" =>
                "El elemento apunta fuera de la carpeta compartida.",
            "Files.RecursiveCopy" =>
                "No se puede copiar una carpeta dentro de sí misma.",
            "Files.Cancelled" =>
                "La operación fue cancelada.",
            _ => "No se pudo completar la operación.",
        };
    }

    // Properties, not methods: the window binds them with x:Static, which
    // only resolves fields and properties.
    public static string QrLabel => "Escanea con la cámara";

    public static string QrUnavailable => "QR no disponible";

    public static string AliasLabel => "Dirección para estudiantes";

    public static string MdnsLabel => "Dirección por nombre del equipo";

    public static string AliasUnavailable =>
        "El nombre local no está disponible en esta red; usa la dirección IP.";
}
