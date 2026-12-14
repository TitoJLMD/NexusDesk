using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace NexusDesk {
 internal static class Health {
    public static bool FrameworkOk(){
        object v=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full","Release",0);
        return Convert.ToInt32(v)>=528040;
    }
    public static bool CanWrite(string folder){
        try{string test=Path.Combine(folder,"prueba-"+Guid.NewGuid().ToString("N")+".tmp");
            using(var f=new FileStream(test,FileMode.CreateNew,FileAccess.Write,FileShare.None,64,FileOptions.DeleteOnClose)){f.WriteByte(1);}
            return true;
        }catch{return false;}
    }
    public static int SelfCheck(string root){
        if(!Environment.Is64BitProcess || !FrameworkOk() || !CanWrite(root))return 1;
        foreach(string name in new[]{"Main.xaml","NexusDesk.ico","LICENSE","CREDITOS.md","LEEME.txt"}){
            using(var embedded=typeof(Program).Assembly.GetManifestResourceStream(name))
                if(embedded==null || embedded.Length==0)return 2;
        }
        State state=State.Default();Store.Pack(state);
        var cfg=Path.Combine(root,@"Datos\perfiles.json");
        if(File.Exists(cfg)) Store.Read(cfg);
        return 0;
    }
    public static string SystemUsage(string path){
        try {var disk=new DriveInfo(Path.GetPathRoot(path));return string.Format("{0:0.0} GB libres de {1:0.0} GB",disk.AvailableFreeSpace/1073741824d,disk.TotalSize/1073741824d);}
        catch{return "Espacio no disponible";}
    }
    public static string Report(Store store){
        var b=new StringBuilder();
        b.AppendLine("NexusDesk "+Program.Version+"    ·    "+DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"));
        b.AppendLine("Windows "+Environment.OSVersion.Version+"    ·    "+(Environment.Is64BitProcess?"x64":"x86"));
        b.AppendLine(".NET Framework 4.8 o posterior    ·    "+(FrameworkOk()?"Correcto":"Verificar"));
        b.AppendLine("Escritura en Datos    ·    "+(CanWrite(store.Root)?"Correcta":"Sin permiso"));
        b.AppendLine("Disco    ·    "+SystemUsage(store.Root));
        b.AppendLine("Perfiles    ·    "+store.Data.Profiles.Count+"      Copias    ·    "+store.ListBackups().Count());
        b.AppendLine();
        foreach(var p in store.Data.Profiles){
            b.AppendLine(p.Name.ToUpperInvariant());
            foreach(var e in p.Items)b.AppendLine((JumpIntoAction.Available(e)?"  OK       ":"  FALTA  ")+e.Name+"  ·  "+e.Kind);
            if(p.Items.Count==0)b.AppendLine("  Sin accesos");
            b.AppendLine();
        }
        return b.ToString();
    }
 }
 // The user supplies a trusted SHA-256 separately. Only known flat files are staged.
 // Never run, overwrite or replace a program here.
 internal static class Upgrade {
    public static readonly string[] Allowed={"NexusDesk.exe","LICENSE","CREDITOS.md","LEEME.txt","VERSION.txt"};
    static string Digest(Stream s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
    public static string Stage(string zip,string expected,string parent,Store store,Version current) {
        expected=(expected??"").Trim();
        if(expected.Length!=64 || !expected.All(c=>Uri.IsHexDigit(c)))throw new InvalidDataException("El SHA-256 debe tener exactamente 64 caracteres hexadecimales.");
        using(var input=File.OpenRead(zip)) {
            if(input.Length>64*1024*1024)throw new InvalidDataException("El archivo supera 64 MB.");
            if(!Store.Same(Digest(input),expected))throw new InvalidDataException("El SHA-256 no coincide. Se canceló la actualización.");
            input.Position=0;
            using(var z=new ZipArchive(input,ZipArchiveMode.Read)){
                if(z.Entries.Count!=Allowed.Length || Allowed.Any(name=>z.Entries.Count(e=>e.FullName==name)!=1)
                    || z.Entries.Any(e=>e.Length<1 || e.Length>32*1024*1024) || z.Entries.Sum(e=>e.Length)>64*1024*1024)
                   throw new InvalidDataException("Este ZIP no tiene la estructura de un paquete de NexusDesk.");
                Version ver;
                using(var reader=new StreamReader(z.GetEntry("VERSION.txt").Open())){
                    if(!Version.TryParse(reader.ReadToEnd().Trim(),out ver) || ver.Build<0 || ver.Revision>=0 || ver<=current)
                        throw new InvalidDataException("El paquete debe contener una versión posterior a la instalada.");
                }
                string folder=Path.Combine(parent,"NexusDesk-"+ver.ToString());
                if(Directory.Exists(folder))throw new IOException("Ya existe esa versión en la carpeta elegida.");
                string staging=Path.Combine(parent,"NexusDesk-preparacion-"+Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(staging);
                try {
                    foreach(string name in Allowed)z.GetEntry(name).ExtractToFile(Path.Combine(staging,name));
                    var exe=AssemblyName.GetAssemblyName(Path.Combine(staging,"NexusDesk.exe"));
                    if(exe.Name!="NexusDesk" || exe.Version.ToString(3)!=ver.ToString() || exe.ProcessorArchitecture!=ProcessorArchitecture.Amd64)
                        throw new InvalidDataException("El programa no corresponde a la versión y arquitectura indicadas.");
                    Directory.CreateDirectory(Path.Combine(staging,"Datos"));
                    store.Export(Path.Combine(staging,@"Datos\perfiles.json"));
                    string notes=Path.Combine(store.Root,"Notas.txt");
                    if(File.Exists(notes))File.Copy(notes,Path.Combine(staging,@"Datos\Notas.txt"));
                    foreach(var name in store.Data.Profiles.Select(p=>p.Photo).Where(n=>!string.IsNullOrEmpty(n)).Distinct()){
                        var picture=Path.Combine(store.Root,"Fondos",name);
                        if(!File.Exists(picture))continue;
                        var dest=Directory.CreateDirectory(Path.Combine(staging,@"Datos\Fondos")).FullName;
                        File.Copy(picture,Path.Combine(dest,name),false);
                    }
                    Directory.Move(staging,folder);
                } finally {
                    if(Directory.Exists(staging)) {
                        foreach(string name in Allowed)File.Delete(Path.Combine(staging,name));
                        string d=Path.Combine(staging,"Datos");
                        if(Directory.Exists(d)){
                            File.Delete(Path.Combine(d,"perfiles.json"));File.Delete(Path.Combine(d,"Notas.txt"));
                            var art=Path.Combine(d,"Fondos");
                            if(Directory.Exists(art)){
                                foreach(string file in Directory.GetFiles(art,"*.jpg"))File.Delete(file);
                                Directory.Delete(art);
                            }
                            Directory.Delete(d);
                        }
                        Directory.Delete(staging);
                    }
                }
                Log.Info("Versión preparada: "+ver);
                return folder;
            }
        }
    }
 }
}
