using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace NexusDesk {
 [DataContract] internal sealed class Entry {
    [DataMember] public string Name;
    [DataMember] public string Target;
    [DataMember] public bool Folder;
    [DataMember] public bool Star;
    [DataMember] public long Last;
    [DataMember] public int Runs;
    public string Kind {get{return Folder?"Carpeta":Target.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)?"Acceso directo":"Aplicación";}}
 }
 [DataContract] internal sealed class Profile {
    [DataMember] public string Name;
    [DataMember] public List<Entry> Items=new List<Entry>();
    [DataMember] public string First;
    [DataMember] public int Scene;
    [DataMember] public string Photo;
    [DataMember] public bool HideClock;
    [DataMember] public List<string> Positions;
    public void ResetDesktop(){Positions=null;}
    public Entry Add(string title,string path,bool folder) {
        var item=new Entry {Name=Store.Title(title),Target=path,Folder=folder,Star=true};
        item.Target=JumpIntoAction.Resolve(item);
        if(!JumpIntoAction.Available(item)) throw new FileNotFoundException("El destino no está disponible.");
        if(Items.Any(e=>Store.Same(e.Target,item.Target))) throw new InvalidOperationException("Ese destino ya está en el perfil.");
        if(Items.Count>=150) throw new InvalidOperationException("Este perfil admite hasta 150 destinos.");
        Items.Add(item);return item;
    }
    public void Remove(Entry item){if(Store.Same(item.Target,First))First=null;Items.Remove(item);}
 }
 [DataContract] internal sealed class State {
    [DataMember] public int Schema=1;
    [DataMember] public int Active;
    [DataMember] public bool Ask;
    [DataMember] public bool Purple;
    [DataMember] public List<Profile> Profiles=new List<Profile>();
    public Profile Current {get{return Profiles[Active];}}
    public Profile NewProfile(string name,bool copy) {
        if(Profiles.Count>=16) throw new InvalidDataException("Se admiten hasta 16 perfiles.");
        name=Store.Title(name);
        if(Profiles.Any(x=>Store.Same(x.Name,name))) throw new InvalidDataException("Ya existe un perfil con ese nombre.");
        var p=new Profile{Name=name};
        if(copy){p.Scene=Current.Scene;p.Photo=Current.Photo;p.HideClock=Current.HideClock;
            if(Current.Positions!=null)p.Positions=new List<string>(Current.Positions);}
        if(copy) foreach(var e in Current.Items) p.Items.Add(new Entry{Name=e.Name,Target=e.Target,Folder=e.Folder,Star=e.Star});
        Profiles.Add(p); Active=Profiles.Count-1;return p;
    }
    public void DeleteCurrent(){
        if(Profiles.Count<=1) throw new InvalidOperationException("Debes conservar un perfil.");
        Profiles.RemoveAt(Active);Active=0;
    }
    public static State Default() {
        var state=new State();
        var p=state.NewProfile("Principal",false);
        var system=Environment.SystemDirectory;
        var doc=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if(Directory.Exists(doc)) p.Add("Documentos",doc,true);
        string note=Path.Combine(system,"notepad.exe"),calc=Path.Combine(system,"calc.exe");
        if(File.Exists(note))p.Add("Bloc de notas",note,false);
        if(File.Exists(calc))p.Add("Calculadora",calc,false);
        return state;
    }
 }
 internal sealed class Store {
    internal readonly string Root,Config,Backups;
    public State Data;
    public string Notice="";
    const int Maximum=2097152;
    public Store(string root) {
        Root=root;Config=Path.Combine(root,"perfiles.json");Backups=Path.Combine(root,"Copias");
        Directory.CreateDirectory(Backups);
    }
    public static string Title(string input) {
        string s=(input??"").Trim();
        if(s.Length<1 || s.Length>52 || s.Any(c=>char.IsControl(c) || char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format))
           throw new InvalidDataException("Escribe un nombre de 1 a 52 caracteres válidos.");
        return s;
    }
    public static bool Same(string a,string b){return string.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
    public static void Validate(State s){
        if(s==null || s.Schema!=1 || s.Profiles==null || s.Profiles.Count<1 || s.Profiles.Count>16 ||
           s.Active<0 || s.Active>=s.Profiles.Count) throw new InvalidDataException("Configuración incompatible o incompleta.");
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var p in s.Profiles) {
            if(p==null || p.Items==null || p.Items.Count>150 || !names.Add(Title(p.Name)))
                throw new InvalidDataException("Hay un perfil duplicado o incorrecto.");
            p.Name=Title(p.Name);
            if(p.Scene<0 || p.Scene>3)p.Scene=0;
            if(p.Positions!=null && (p.Positions.Count>180 || p.Positions.Any(x=>x==null || x.Length>1200)))p.Positions=null;
            if(!string.IsNullOrEmpty(p.Photo) && !System.Text.RegularExpressions.Regex.IsMatch(p.Photo,@"\A[0-9a-f]{32}\.jpg\z"))p.Photo=null;
            var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(var e in p.Items) {
                if(e==null || e.Runs<0 || e.Last<0 || e.Last>DateTime.MaxValue.Ticks || !paths.Add(JumpIntoAction.Resolve(e)))
                    throw new InvalidDataException("Hay un acceso inválido o duplicado.");
                e.Name=Title(e.Name);e.Target=JumpIntoAction.Resolve(e);
            }
            if(!string.IsNullOrEmpty(p.First) && !paths.Contains(p.First)) throw new InvalidDataException("Destino inicial inválido.");
        }
    }
    static DataContractJsonSerializer Codec(){return new DataContractJsonSerializer(typeof(State));}
    public static byte[] Pack(State s){
        Validate(s);using(var m=new MemoryStream()){Codec().WriteObject(m,s);if(m.Length>Maximum)throw new InvalidDataException("El perfil supera 2 MB.");return m.ToArray();}
    }
    public static State Read(string file) {
        using(var f=File.OpenRead(file)){
            if(f.Length>Maximum)throw new InvalidDataException("La copia supera 2 MB.");
            var s=(State)Codec().ReadObject(f);Validate(s);return s;
        }
    }
    string Stamp(){return DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,6);}
    public IEnumerable<string> ListBackups(){return Directory.GetFiles(Backups,"*.json").OrderByDescending(x=>Path.GetFileName(x));}
    public void Load(){
        if(File.Exists(Config)) {
            try {Data=Read(Config);return;}
            catch(Exception ex){
                Log.Error(ex);
                string keep=Path.Combine(Root,"perfil-danado-"+Stamp()+".json");
                File.Move(Config,keep);
                foreach(string backup in ListBackups()){
                    try {Data=Read(backup);break;}catch(Exception){continue;}
                }
                Notice=Data==null?"Se guardó el archivo dañado y se creó el perfil inicial.":"Se recuperó la última copia válida. Conservamos el archivo dañado.";
                if(Data!=null){Data.Ask=true;foreach(var p in Data.Profiles)p.First=null;}
                Log.Info(Notice);
            }
        }
        if(Data==null)Data=State.Default();
        Save();
    }
    internal static void Atomic(string file,byte[] bytes,string backup) {
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                f.Write(bytes,0,bytes.Length);f.Flush(true);
            }
            if(File.Exists(file))File.Replace(temp,file,backup);
            else File.Move(temp,file);
        } finally {if(File.Exists(temp))File.Delete(temp);}
    }
    public void Save(){
        var bytes=Pack(Data);
        Atomic(Config,bytes,Path.Combine(Backups,Stamp()+"-auto.json"));
        try {
            foreach(var path in ListBackups().Where(a=>a.EndsWith("-auto.json",StringComparison.OrdinalIgnoreCase)).Skip(10))File.Delete(path);
        } catch(Exception ex){Log.Error(ex);}
    }
    public void Change(Action action){
        var before=Pack(Data);
        try{action();Save();}
        catch{using(var mem=new MemoryStream(before))Data=(State)Codec().ReadObject(mem);throw;}
    }
    public string Snapshot(){
        var file=Path.Combine(Backups,Stamp()+"-manual.json");Export(file);Log.Info("Copia manual creada.");return file;
    }
    public void Export(string file){
        if(Same(Path.GetFullPath(file),Path.GetFullPath(Config)))throw new InvalidOperationException("Elige un archivo distinto al perfil activo.");
        Atomic(file,Pack(Data),null);
    }
    public void Restore(string path,bool external){
        var next=Read(path);
        if(external){next.Ask=true;foreach(var p in next.Profiles)p.First=null;}
        Change(()=>Data=next);
        Log.Info(external?"Copia importada con confirmación de apertura.":"Perfiles restaurados.");
    }
 }
}
