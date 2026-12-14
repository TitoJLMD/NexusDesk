// Adapted from SalsaNOW/Background/JumpIntoAction.cs (StartProgramAsync).
// Only an explicit local selection or a user-confirmed profile action can start a program.
using System;
using System.Diagnostics;
using System.IO;
namespace NexusDesk {
 internal static class JumpIntoAction {
    public static string Local(string path) {
        if(String.IsNullOrWhiteSpace(path) || path.Length<3 || path.Length>1024 ||
           !char.IsLetter(path[0]) || path[1]!=':' || path[2]!='\\' || path.IndexOf(':',2)>=0 ||
           path.IndexOfAny(Path.GetInvalidPathChars())>=0)
            throw new InvalidDataException("Selecciona una ruta local de Windows.");
        string full=Path.GetFullPath(path);
        if(new DriveInfo(Path.GetPathRoot(full)).DriveType==DriveType.Network)
            throw new InvalidDataException("Elige una carpeta de un disco local.");
        return full;
    }
    public static string Resolve(Entry item) {
        string path=Local(item.Target);
        if(!item.Folder && !path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) &&
                           !path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Solo se admiten programas .exe y accesos .lnk.");
        if(String.Equals(path,typeof(Program).Assembly.Location,StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("NexusDesk ya está abierto.");
        return path;
    }
    public static bool Available(Entry item) {
        try {string p=Resolve(item); return item.Folder?Directory.Exists(p):File.Exists(p);}
        catch(Exception) {return false;}
    }
    public static void Start(Entry item) {
        string path=Resolve(item);
        if(!Available(item)) throw new FileNotFoundException("No se encuentra el destino. Usa «Cambiar ruta» para volver a localizarlo.");
        var start=new ProcessStartInfo {FileName=path,UseShellExecute=true};
        string extension=Path.GetExtension(path);
        bool shortcut=extension.Equals(".lnk",StringComparison.OrdinalIgnoreCase);
        if(!shortcut && !item.Folder) {
            string folder=Path.GetDirectoryName(path);
            if(!string.IsNullOrEmpty(folder)) start.WorkingDirectory=folder;
        }
        using(Process launched=Process.Start(start)) { }
        Log.Info("Apertura solicitada · "+item.Name);
    }
 }
}
