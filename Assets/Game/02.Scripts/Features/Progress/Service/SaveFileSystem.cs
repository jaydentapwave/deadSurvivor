using System.IO;

public sealed class SaveFileSystem : ISaveFileSystem
{
    public string Read(string path) => File.ReadAllText(path);
    public void CreateDirectory(string path) => Directory.CreateDirectory(path);
    public void Write(string path, string contents) => File.WriteAllText(path, contents);
    public void Replace(string source, string destination) => File.Replace(source, destination, null);
    public void Move(string source, string destination) => File.Move(source, destination);
    public void Delete(string path) => File.Delete(path);
    public bool Exists(string path) => File.Exists(path);
}
