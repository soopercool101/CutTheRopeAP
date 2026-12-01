using System.Diagnostics;

namespace CutTheRope.Linux;

public static class ContentConverter
{
    public static async Task ConvertContent()
    {
        var ffmpeg = PathUtils.SearchInPath("ffmpeg");
        if (ffmpeg is null)
        {
            // FFMPEG is not available
            return;
        }
        
        var audioFiles = Directory.EnumerateFiles("content", "*.wma", new EnumerationOptions()
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true
        });
        foreach (var audioFile in audioFiles)
        {
            var newFile = Path.ChangeExtension(audioFile, ".ogg");
            if (File.Exists(newFile))
            {
                continue;
            }
            
            // Convert this file to vorbis format with FFMPEG
            var process = new Process();
            process.StartInfo.FileName = ffmpeg;
            process.StartInfo.ArgumentList.Add("-y");
            process.StartInfo.ArgumentList.Add("-i");
            process.StartInfo.ArgumentList.Add(audioFile);
            process.StartInfo.ArgumentList.Add("-c:a");
            process.StartInfo.ArgumentList.Add("libvorbis");
            process.StartInfo.ArgumentList.Add(newFile);
            process.StartInfo.RedirectStandardError = true;
            process.Start();
            
            await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            if (process.ExitCode != 0)
            {
                File.Delete(newFile);
                continue;
            }
            
            var xnb = Path.ChangeExtension(newFile, ".xnb");
            var bytes = await File.ReadAllBytesAsync(xnb);
            var indexOfWma = bytes.IndexOf(".wma"u8);
            ".ogg"u8.CopyTo(bytes.AsSpan()[indexOfWma..]);
            await File.WriteAllBytesAsync(xnb, bytes);
        }
    }
}