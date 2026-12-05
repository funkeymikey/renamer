using System;
using System.Collections.Generic;
using System.IO;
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

      Regex ideal = new Regex(@"(?<year>\d\d\d\d)-(?<month>\d\d)-(?<day>\d\d) (?<hour>\d\d)\.(?<minute>\d\d)\.(?<second>\d\d)\.(jpg|mp4)");

      Regex[] regexes = new Regex[]{
        new Regex(@"IMG(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\(\d\))?.*.[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\(\d\))?.[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"(?<year>\d\d\d\d)\.(?<month>\d\d)\.(?<day>\d\d) (?<hour>\d\d)-(?<minute>\d\d)-(?<second>\d\d).[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"(?<year>\d\d\d\d)-(?<month>\d\d)-(?<day>\d\d) (?<hour>\d\d)\.(?<minute>\d\d)\.(?<second>\d\d)(-\d)?.[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"(?<year>\d\d\d\d)-(?<month>\d\d)-(?<day>\d\d) (?<hour>\d\d),(?<minute>\d\d),(?<second>\d\d).[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(_\d\d\d)?.[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(_\d)?.[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"BURST(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d_COVER)?.[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"^IMG_(?<year>\d{4})(?<month>\d{2})(?<day>\d{2})_(?<hour>\d{2})(?<minute>\d{2})(?<second>\d{2})\.heic$", RegexOptions.IgnoreCase),
      };

      Regex[] utcRegexes = new Regex[]{
        new Regex(@"PXL_(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d)?.[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"PXL_(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d)?.NIGHT?.[jpg|jpeg]", RegexOptions.IgnoreCase),
        new Regex(@"PXL_(?<year>\d\d\d\d)(?<month>\d\d)(?<day>\d\d)_(?<hour>\d\d)(?<minute>\d\d)(?<second>\d\d)(\d\d\d)?.MP?.[jpg|jpeg]", RegexOptions.IgnoreCase),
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
        string[] parts = path.Split(@"\");
        string filename = parts[parts.Length - 1];

        //if it's the way i want it, then skip
        if (ideal.IsMatch(filename))
          continue;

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

        foreach (Regex regex in movieRegexes)
        {
          if (regex.IsMatch(filename))
          {
            match = regex.Match(filename);
            extension = "mp4";
            break;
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

        if (Path.GetExtension(filename).Equals(".heic", StringComparison.OrdinalIgnoreCase))
        {
          Console.WriteLine($"converting {filename} to {newName}");

          if (File.Exists(newPath))
          {
            Console.WriteLine($"destination already exists: {newName}");
            continue;
          }

          using (var image = new MagickImage(path))
          {
            image.AutoOrient();
            image.Format = MagickFormat.Jpeg;
            image.Quality = 95;
            image.Write(newPath);
          }

          // Delete the original after successful conversion
          File.Delete(path);
        }
        else
        {
          Console.WriteLine($"renaming {filename} to {newName}");
          File.Move(path, newPath);
        }
      }

      //output these unmatched messsages all at the end
      foreach (string fileToRename in unmatchedFiles)
      {
        Console.WriteLine($"need to rename {fileToRename}");
      }

    }

  }
}