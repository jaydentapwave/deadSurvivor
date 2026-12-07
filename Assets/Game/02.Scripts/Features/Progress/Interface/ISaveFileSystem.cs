public interface ISaveFileSystem
{
    string Read(string path);
    void CreateDirectory(string path);
    void Write(string path, string contents);
    void Replace(string source, string destination);
    void Move(string source, string destination);
    void Delete(string path);
    bool Exists(string path);
}
