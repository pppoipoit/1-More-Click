using System;
using System.IO;
using System.Text;

class Program
{
    static void Main()
    {
        string filePath = @"e:\Project\1 More Click\1 More Click v0.5\src\1MoreClick.App\Views\BackgroundCfgTab.xaml.cs";
        
        byte[] bom = new byte[2];
        using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        {
            fs.Read(bom, 0, 2);
        }
        
        Encoding encoding;
        if (bom[0] == 0xFF && bom[1] == 0xFE)
            encoding = Encoding.Unicode;
        else if (bom[0] == 0xFE && bom[1] == 0xFF)
            encoding = Encoding.BigEndianUnicode;
        else
            encoding = Encoding.Unicode;
        
        string content = File.ReadAllText(filePath, encoding);