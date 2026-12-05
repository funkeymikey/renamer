
using System;
using System.Collections.Generic;
using System.IO;
using System.Diagnostics;
using System.Globalization;
using ImageMagick;
using System.Text.RegularExpressions;

namespace renamer
{
  class Program
  {
    static void Main(string[] args)
    {

      // to adjust date/time exif metadata:
      // video/mp4 (NB: timezones are weird):
      //  > "exiftool.exe" -QuickTime:CreateDate="$year:$month:$day $hour:$min:$sec" "$fileName"

      // images:
      //  > exiftool -SubSecDateTimeOriginal="2022:12:12 12:00:00.24-08:00" /path/to/files/
      // C:\Users\mike\Downloads\exiftool-12.71>"exiftool(-k).exe" -SubSecDateTimeOriginal="2023:10:28 17:00:37.24-05:00" "C:\Users\mike\OneDrive\Pictures\Children\New\10 - October\2023-10-28 17.00.37.jpg"

      // dotnet run
      string directory = @"C:\Users\mike\OneDrive\Pictures\Children\New\07 - July";
      string[] files = Directory.GetFiles(directory);

      Regex ideal = new Regex(@"^(?<year>\d\d\d\d)-(?<month>\d\d)-(?<day>\d\d) (?<hour>\d\d)\.(?<minute>\d\d)\.(?<second>\d\d)\.(jpg|mp4)$", RegexOptions.IgnoreCase);

      Regex[] regexes = new Regex[]{
        new Regex(@"^IMG(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\(\d\))?.*\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\(\d\))?\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^(?<year>\d\d\d\d)\.(?<month>\d\d)\.(?<day>\d\d) (?<hour>\d\d)-(?<minute>\d\d)-(?<second>\d\d)\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^(?<year>\d\d\d\d)-(?<month>\d\d)-(?<day>\d\d) (?<hour>\d\d)\.(?<minute>\d\d)\.(?<second>\d\d)(-\d)?\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^(?<year>\d\d\d\d)-(?<month>\d\d)-(?<day>\d\d) (?<hour>\d\d),(?<minute>\d\d),(?<second>\d\d)\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(_\d\d\d)?\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(_\d)?\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^BURST(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d_COVER)?\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^IMG_(?<year>\d{4})(?<month>\d{2})(?<day>\d{2})_(?<hour>\d{2})(?<minute>\d{2})(?<second>\d{2})\.heic$", RegexOptions.IgnoreCase),
      };

      Regex[] utcRegexes = new Regex[]{
        new Regex(@"^PXL_(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d)?\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^PXL_(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d)?\.NIGHT\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^PXL_(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d)?\.MP\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^PXL_(?<year>\d{4})(?<month>\d{2})(?<day>\d{2})_(?<hour>\d{2})(?<minute>\d{2})(?<second>\d{2})\d{3}\.TS-\d{3}(\.MP)?\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
      };

      Regex[] movieRegexes = new Regex[]{
        new Regex(@"^PXL_(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d)?( - Trim)?\.mp4$", RegexOptions.IgnoreCase),
        new Regex(@"^VID_(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d)?( - Trim)?\.mp4$", RegexOptions.IgnoreCase),
        new Regex(@"^VID(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\(\d\))?( - Trim)?\.mp4$", RegexOptions.IgnoreCase),
      };

      Regex[] epochRegexes = new Regex[]
      {
        new Regex(@"^(?<timestamp>\d{13})\.(jpg|jpeg)$", RegexOptions.IgnoreCase),
        new Regex(@"^(?<timestamp>\d{13})\.mp4$", RegexOptions.IgnoreCase),
      };

      List<string> unmatchedFiles = new List<string>();

      foreach (string path in files)
      {
        string filename = Path.GetFileName(path);

        //if it's already named correctly, just check the metadata
        if (ideal.IsMatch(filename))
        {
          EnsureDateTaken(path);
          continue;
        }

        bool isUtc = false;
        Match match = null;
        string extension = "jpg";

        //find if any localtime regexes match
        foreach (Regex regex in regexes)
        {
          if (regex.IsMatch(filename))
          {
            match = regex.Match(filename);
            break;
          }
        }

        //check the movie regexes
        if (match == null)
        {
          foreach (Regex regex in movieRegexes)
          {
            if (regex.IsMatch(filename))
            {
              match = regex.Match(filename);
              extension = "mp4";
              break;
            }
          }
        }

        //if none of the local regexes matched, check the utc regexes
        if (match == null)
        {
          foreach (Regex regex in utcRegexes)
          {
            if (regex.IsMatch(filename))
            {
              match = regex.Match(filename);
              isUtc = true;
              break;
            }
          }
        }

        //if none of the other regexes matched, check the epoch regexes
        if (match == null)
        {
          foreach (Regex regex in epochRegexes)
          {
            if (regex.IsMatch(filename))
            {
              match = regex.Match(filename);
              extension = Path.GetExtension(filename).Equals(".mp4", StringComparison.OrdinalIgnoreCase)
                  ? "mp4"
                  : "jpg";
              break;
            }
          }
        }

        //if it's not ideal, and there's no matching regex, then log it
        if (match == null)
        {
          unmatchedFiles.Add(filename);
          continue;
        }

        //find the new name for the file
        string newName;

        if (match.Groups["timestamp"].Success)
        {
          long timestamp = long.Parse(match.Groups["timestamp"].Value);
          DateTime localDate = DateTimeOffset
              .FromUnixTimeMilliseconds(timestamp)
              .LocalDateTime;

          newName = $"{localDate:yyyy-MM-dd HH.mm.ss}.{extension}";
        }
        else if (isUtc)
        {
          int yearUtc = int.Parse(match.Groups["year"].Value);
          int monthUtc = int.Parse(match.Groups["month"].Value);
          int dayUtc = int.Parse(match.Groups["day"].Value);
          int hourUtc = int.Parse(match.Groups["hour"].Value);
          int minuteUtc = int.Parse(match.Groups["minute"].Value);
          int secondUtc = int.Parse(match.Groups["second"].Value);

          DateTime utcDate = new DateTime(yearUtc, monthUtc, dayUtc, hourUtc, minuteUtc, secondUtc, DateTimeKind.Utc);
          DateTime localDate = utcDate.ToLocalTime();

          newName = $"{localDate:yyyy-MM-dd HH.mm.ss}.{extension}";
        }
        else
        {
          string year = match.Groups["year"].Value;
          string month = match.Groups["month"].Value;
          string day = match.Groups["day"].Value;
          string hour = match.Groups["hour"].Value;
          string minute = match.Groups["minute"].Value;
          string second = match.Groups["second"].Value;

          newName = $"{year}-{month}-{day} {hour}.{minute}.{second}.{extension}";
        }

        //perform the rename or conversion
        string newPath = Path.Combine(directory, newName);
        bool isHeic = Path.GetExtension(filename).Equals(".heic", StringComparison.OrdinalIgnoreCase);

        //make sure the destination doesn't already exist
        if (File.Exists(newPath))
        {
          Console.WriteLine($"destination already exists: {newName}");
          continue;
        }

        if (isHeic)
        {
          Console.WriteLine($"converting {filename} to {newName}");

          using (var image = new MagickImage(path))
          {
            image.AutoOrient();
            image.Format = MagickFormat.Jpeg;
            image.Quality = 95;
            image.Write(newPath);
          }
        }
        else
        {
          Console.WriteLine($"renaming {filename} to {newName}");
          File.Move(path, newPath);
        }

        //ensure the date taken matches the filename
        EnsureDateTaken(newPath);

        //delete the original HEIC after successful conversion and metadata update
        if (isHeic)
        {
          File.Delete(path);
        }
      }

      //output these unmatched messages all at the end
      foreach (string fileToRename in unmatchedFiles)
      {
        Console.WriteLine($"need to rename {fileToRename}");
      }

    }

    //ensure the EXIF date taken matches the filename
    static void EnsureDateTaken(string path)
    {
      //only process JPEG images
      if (!Path.GetExtension(path).Equals(".jpg", StringComparison.OrdinalIgnoreCase))
        return;

      string filename = Path.GetFileName(path);

      //extract the desired date from the filename
      if (!DateTime.TryParseExact(
          Path.GetFileNameWithoutExtension(path),
          "yyyy-MM-dd HH.mm.ss",
          CultureInfo.InvariantCulture,
          DateTimeStyles.None,
          out DateTime desiredDate))
      {
        throw new IOException($"Unable to determine date taken from filename: {filename}");
      }

      string desiredDateString = desiredDate.ToString(
          "yyyy:MM:dd HH:mm:ss",
          CultureInfo.InvariantCulture);

      //read the existing EXIF date
      string existingDate = RunExifTool(
          "-s3",
          "-f",
          "-EXIF:DateTimeOriginal",
          path
      ).Trim();

      //if the date already matches, there's nothing to do
      if (existingDate == desiredDateString)
        return;

      //log whether we're setting or correcting the date
      if (string.IsNullOrWhiteSpace(existingDate) || existingDate == "-")
      {
        Console.WriteLine($"setting date taken for {filename}: {desiredDateString}");
      }
      else
      {
        Console.WriteLine($"correcting date taken for {filename}: {existingDate} -> {desiredDateString}");
      }

      //update the EXIF date
      RunExifTool(
          "-overwrite_original",
          "-P",
          $"-EXIF:DateTimeOriginal={desiredDateString}",
          path
      );

      //verify the EXIF date was successfully updated
      string updatedDate = RunExifTool(
          "-s3",
          "-f",
          "-EXIF:DateTimeOriginal",
          path
      ).Trim();

      if (updatedDate != desiredDateString)
      {
        throw new IOException($"Failed to update date taken for {filename}");
      }
    }

    //execute ExifTool and return its output
    static string RunExifTool(params string[] arguments)
    {
      var startInfo = new ProcessStartInfo
      {
        FileName = @"C:\Users\mike\Downloads\exiftool-12.71\exiftool.exe",
        UseShellExecute = false,
        CreateNoWindow = true,
        RedirectStandardOutput = true
      };

      foreach (string argument in arguments)
      {
        startInfo.ArgumentList.Add(argument);
      }

      using (var process = Process.Start(startInfo))
      {
        if (process == null)
          throw new IOException("Unable to start ExifTool");

        string output = process.StandardOutput.ReadToEnd();

        process.WaitForExit();

        if (process.ExitCode != 0)
          throw new IOException($"ExifTool failed: {output}");

        return output;
      }
    }

  }
}
