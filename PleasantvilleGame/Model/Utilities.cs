using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Serialization;
namespace PleasantvilleGame
{
   public class Utilities
   {
      public const int NO_RESULT = -100;
      public const int STACK = 3;
      public const double ZOOM = 1.0;
      private const int NUM_RANDOM_GEN = 13;
      public readonly static int STD_WAIT = 10;
      //--------------------------------------------
      public readonly static System.Windows.Media.Color theBlackColor = System.Windows.Media.Colors.Black;
      public readonly static System.Windows.Media.Color thePinkColor = System.Windows.Media.Colors.Pink;           // Conversations
      public readonly static System.Windows.Media.Color thePurpleColor = System.Windows.Media.Colors.Purple;       // Interogations
      public readonly static System.Windows.Media.Color theRosyBrownColor = System.Windows.Media.Colors.RosyBrown; // Implant Removal
      public readonly static System.Windows.Media.Color theBloodColor = System.Windows.Media.Colors.Red;
      public readonly static System.Windows.Media.Color theTownControlledColor = System.Windows.Media.Color.FromArgb(0xFF, 0x33, 0xAA, 0x33);
      public readonly static System.Windows.Media.Color theAlienControlledColor = System.Windows.Media.Color.FromArgb(0xFF, 0xFF, 0xD5, 0x00);
      public readonly static System.Windows.Media.Color theSkepticalColor = System.Windows.Media.Color.FromArgb(0xFF, 0xF2, 0xDE, 0x9B);
      public readonly static System.Windows.Media.Color theWaryColor = System.Windows.Media.Color.FromArgb(0xFF, 0x87, 0xE5, 0x87);
      public readonly static System.Windows.Media.Color theNeutralColor = System.Windows.Media.Color.FromArgb(0xFF, 0x87, 0xE5, 0x87);
      //--------------------------------------------
      public readonly static SolidColorBrush theSolidColorBrushBlack = new SolidColorBrush() { Color = theBlackColor };
      public readonly static SolidColorBrush theSolidColorBrushPink = new SolidColorBrush() { Color = thePinkColor };     // Conversations
      public readonly static SolidColorBrush theSolidColorBrushPurple = new SolidColorBrush() { Color = thePurpleColor };     // Interogations
      public readonly static SolidColorBrush theSolidColorBrushRosyBrown = new SolidColorBrush() { Color = theRosyBrownColor };     // Implant Removal
      public readonly static SolidColorBrush theBrushBlood = new SolidColorBrush() { Color = theBloodColor };
      public readonly static SolidColorBrush theBrushRegionClear = new SolidColorBrush() { Color = System.Windows.Media.Color.FromArgb(0, 0, 1, 0) };
      public readonly static SolidColorBrush theTownControlledBrush = new SolidColorBrush() { Color = theTownControlledColor };
      public readonly static SolidColorBrush theAlienControlledBrush = new SolidColorBrush() { Color = theAlienControlledColor };
      public readonly static SolidColorBrush theSkepticalBrush = new SolidColorBrush() { Color = theSkepticalColor };
      public readonly static SolidColorBrush theWaryBrush = new SolidColorBrush() { Color = theWaryColor };
      public readonly static SolidColorBrush theNeutralBrush = new SolidColorBrush() { Color = theNeutralColor };
      //--------------------------------------------
      public static int MapItemNum { set; get; } = 1000;
      //--------------------------------------------
      public static double ZoomCanvas { get; set; } = 1.5;
      public static double theMapItemOffset = 20;
      public static double theMapItemSize = 40;  // size of a MapItem black
      public static int theStackSize = 1000;
      //--------------------------------------------
      static private int theRandomIndex = 0;
      private static readonly Random[] theRandoms = new Random[NUM_RANDOM_GEN]; // default seed is System time 
      static public Random RandomGenerator
      {
         get
         {
            int newIndex = theRandomIndex + 3;
            if (NUM_RANDOM_GEN <= newIndex)
               newIndex = newIndex - NUM_RANDOM_GEN;
            theRandomIndex = newIndex;
            for (int i = 0; i < 4; i++)
               Thread.Sleep(theRandoms[theRandomIndex].Next(3));
            return theRandoms[theRandomIndex];
         }
      }
      public static void InitializeRandomNumGenerators()
      {
         theRandoms[0] = new Random(); // default seed is System time 
         for (int i = 1; i < NUM_RANDOM_GEN; i++)
         {
            int seed = 265535;
            for (int j = 0; j < i; j++)
            {
               seed += theRandoms[j].Next(seed);
               if (5 < j)
                  break;
            }
            theRandoms[i] = new Random(seed);
         }
      }
      //--------------------------------------------
      public static DateTime GetBuildDate(Assembly assembly)
      {
         const string BuildVersionMetadataPrefix = "+build";

         var attribute = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
         if (attribute?.InformationalVersion != null)
         {
            var value = attribute.InformationalVersion;
            var index = value.IndexOf(BuildVersionMetadataPrefix);
            if (index > 0)
            {
               value = value.Substring(index + BuildVersionMetadataPrefix.Length);
               if (DateTime.TryParseExact(value, "yyyyMMddHHmmss", CultureInfo.InvariantCulture, DateTimeStyles.None, out var result))
               {
                  return result;
               }
            }
         }
         return default;
      }
      //--------------------------------------------
      static public string GetTime(int hour, int min)
      {
         StringBuilder sb = new StringBuilder();
         if (hour < 10)
            sb.Append('0');
         sb.Append(hour.ToString());
         sb.Append(':');
         if (min < 15)
            sb.Append('0');
         sb.Append(min.ToString());
         return sb.ToString();
      }
      //--------------------------------------------
      static public int DiffInDates(string day1, string day2)
      {
         if (10 != day1.Length)
         {
            Logger.Log(LogEnum.LE_ERROR, "DiffInDates(): 10 != day1.Length for day1=" + day1);
            return -1000;
         }
         if (10 != day2.Length)
         {
            Logger.Log(LogEnum.LE_ERROR, "DiffInDates(): 10 != day1.Length for day1=" + day2);
            return -1000;
         }
         try
         {
            string sDay1Month = day1.Substring(0, 2);  // "07"
            string sDay1Day = day1.Substring(3, 2);    // "28"
            string sDay1Year = day1.Substring(6);      // "1944" 
            //------------------------------------------------
            string sDay2Month = day2.Substring(0, 2);  // "08"
            string sDay2Day = day2.Substring(3, 2);    // "10"
            string sDay2Year = day2.Substring(6);      // "1944" 
            //------------------------------------------------
            DateTime startDate = new DateTime(Int32.Parse(sDay1Year), Int32.Parse(sDay1Month), Int32.Parse(sDay1Day));
            DateTime endDate = new DateTime(Int32.Parse(sDay2Year), Int32.Parse(sDay2Month), Int32.Parse(sDay2Day));
            TimeSpan difference = endDate.Subtract(startDate);
            return difference.Days;
         }
         catch (Exception e)
         {
            Logger.Log(LogEnum.LE_ERROR, "DiffInDates(): e=\n" + e.ToString());
            return -1000;
         }
      }
      //--------------------------------------------
      public static string RemoveSpaces(string aLine)
      {
         string[] aStringArray1 = aLine.Split(new char[] { '"' });
         int length = aStringArray1.Length;
         if (0 == length % 2)
         {
            Logger.Log(LogEnum.LE_ERROR, "RemoveSpaces(): 0 == length % 2 for aLine=" + aLine);
            return "ERROR";
         }
         for (int i = 0; i < aStringArray1.Length; i += 2)
         {
            string aSubString = "";
            string[] aStringArray2 = aStringArray1[i].Split(new char[] { ' ' });
            foreach (string aString in aStringArray2)
               aSubString += aString;
            aStringArray1[i] = aSubString;
         }
         StringBuilder sb = new StringBuilder();
         foreach (string aString in aStringArray1)
            sb.Append(aString);
         aLine = sb.ToString();
         return aLine;
      }
      public static bool IsSubstring(string parentString, string substring) // Find if S2 is a substring of S1
      {
         int lenParentString = parentString.Length;
         int lenSubstring = substring.Length;
         for (int i = 0; i <= lenParentString - lenSubstring; i++) // A loop to slide pat[] one by one
         {
            int j;
            for (j = 0; j < lenSubstring; j++)  // For current index i, check for pattern match 
               if (parentString[i + j] != substring[j])
                  break;
            if (j == lenSubstring)
               return true;
         }
         return false;
      }
      public static System.Windows.Input.Cursor ConvertToCursor(UIElement control, System.Windows.Point hotSpot)
      {
         //--------------------------------------------
         var pngStream = new MemoryStream(); // convert FrameworkElement to PNG stream
         control.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
         Rect rect = new Rect(0, 0, control.DesiredSize.Width, control.DesiredSize.Height);
         RenderTargetBitmap rtb = new RenderTargetBitmap((int)control.DesiredSize.Width, (int)control.DesiredSize.Height, 96, 96, PixelFormats.Pbgra32);
         control.Arrange(rect);
         rtb.Render(control);
         //--------------------------------------------
         PngBitmapEncoder png = new PngBitmapEncoder();
         png.Frames.Add(BitmapFrame.Create(rtb));
         png.Save(pngStream);
         //--------------------------------------------
         var cursorStream = new MemoryStream(); // write cursor header info
         cursorStream.Write(new byte[2] { 0x00, 0x00 }, 0, 2);                               // ICONDIR: Reserved. Must always be 0.
         cursorStream.Write(new byte[2] { 0x02, 0x00 }, 0, 2);                               // ICONDIR: Specifies image type: 1 for icon (.ICO) image, 2 for cursor (.CUR) image. Other values are invalid
         cursorStream.Write(new byte[2] { 0x01, 0x00 }, 0, 2);                               // ICONDIR: Specifies number of images in the file.
         cursorStream.Write(new byte[1] { (byte)control.DesiredSize.Width }, 0, 1);          // ICONDIRENTRY: Specifies image width in pixels. Can be any number between 0 and 255. Value 0 means image width is 256 pixels.
         cursorStream.Write(new byte[1] { (byte)control.DesiredSize.Height }, 0, 1);         // ICONDIRENTRY: Specifies image height in pixels. Can be any number between 0 and 255. Value 0 means image height is 256 pixels.
         cursorStream.Write(new byte[1] { 0x00 }, 0, 1);                                     // ICONDIRENTRY: Specifies number of colors in the color palette. Should be 0 if the image does not use a color palette.
         cursorStream.Write(new byte[1] { 0x00 }, 0, 1);                                     // ICONDIRENTRY: Reserved. Should be 0.
         cursorStream.Write(new byte[2] { (byte)hotSpot.X, 0x00 }, 0, 2);                    // ICONDIRENTRY: Specifies the horizontal coordinates of the hotspot in number of pixels from the left.
         cursorStream.Write(new byte[2] { (byte)hotSpot.Y, 0x00 }, 0, 2);                    // ICONDIRENTRY: Specifies the vertical coordinates of the hotspot in number of pixels from the top.
         cursorStream.Write(new byte[4] { (byte)(pngStream.Length & 0x000000FF), (byte)((pngStream.Length & 0x0000FF00) >> 0x08), (byte)((pngStream.Length & 0x00FF0000) >> 0x10), (byte)((pngStream.Length & 0xFF000000) >> 0x18) }, 0, 4); // ICONDIRENTRY: Specifies the size of the image's data in bytes
         cursorStream.Write(new byte[4] { 0x16, 0x00, 0x00, 0x00 }, 0, 4); // ICONDIRENTRY: Specifies the offset of BMP or PNG data from the beginning of the ICO/CUR file
         pngStream.Seek(0, SeekOrigin.Begin); // copy PNG stream to cursor stream
         pngStream.CopyTo(cursorStream);
         cursorStream.Seek(0, SeekOrigin.Begin); // return cursor stream
         return new System.Windows.Input.Cursor(cursorStream);
      }
      public static string Serialize<T>(T t)
      {
         try // XML serializer does not work for Interfaces
         {
            StringWriter sw = new StringWriter();
            XmlWriter xw = XmlWriter.Create(sw);
            new XmlSerializer(typeof(T)).Serialize(xw, t);
            return sw.GetStringBuilder().ToString();
         }
         catch (Exception e)
         {
            Logger.Log(LogEnum.LE_ERROR, "Serialize(): e=" + e.ToString());
            return "";
         }
      }
      public static T? Deserialize<T>(string s_xml)
      {
         try // XML serializer does not work for Interfaces
         {
            StringReader reader = new StringReader(s_xml);
            XmlReader xw = XmlReader.Create(reader);
            XmlSerializer serializer = new XmlSerializer(typeof(T));
            object? obj = serializer.Deserialize(xw);
            if (null == obj)
            {
               var type = typeof(T);
               Logger.Log(LogEnum.LE_ERROR, "Deserialize(): serializer returned null for s=" + s_xml + " T=" + type.ToString());
               return default;
            }
            return (T)obj;
         }
         catch (DirectoryNotFoundException dirException)
         {
            var type = typeof(T);
            Logger.Log(LogEnum.LE_ERROR, "Deserialize(): s=" + s_xml + " T=" + type.ToString() + "\ndirException=" + dirException.ToString());
            return default;
         }
         catch (FileNotFoundException fileException)
         {
            var type = typeof(T);
            Logger.Log(LogEnum.LE_ERROR, "Deserialize(): s=" + s_xml + " T=" + type.ToString() + "\nfileException=" + fileException.ToString());
            return default;
         }
         catch (IOException ioException)
         {
            var type = typeof(T);
            Logger.Log(LogEnum.LE_ERROR, "Deserialize(): s=" + s_xml + " T=" + type.ToString() + "\nioException=" + ioException.ToString());
            return default;
         }
         catch (Exception ex)
         {
            var type = typeof(T);
            Logger.Log(LogEnum.LE_ERROR, "Deserialize(): s=" + s_xml + " T=" + type.ToString() + "\nex=" + ex.ToString());
            return default;
         }
      }
      //--------------------------------------------
      static public long CombinationCount(int n, int r)
      {
         if (r < 0 || r > n) return 0;
         return Factorial(n) / (Factorial(r) * Factorial(n - r));
      } // Calculate nCr using factorial formula
      static public long Factorial(int num)
      {
         long result = 1;
         for (int i = 2; i <= num; i++)
            result *= i;
         return result;
      }
      static public void GenerateCombinations<T>(List<T> items, int r, List<T> current, int index)
      {
         if (current.Count == r)
         {
            Console.WriteLine(string.Join(", ", current));
            return;
         }
         for (int i = index; i < items.Count; i++)
         {
            current.Add(items[i]);
            GenerateCombinations(items, r, current, i + 1);
            current.RemoveAt(current.Count - 1);
         }
      }
      static public double GetStandardDeviation(IEnumerable<double> values)
      {
         double avg = values.Average();
         double sumOfSquares = values.Sum(v => Math.Pow(v - avg, 2));
         return Math.Sqrt(sumOfSquares / (values.Count() - 1)); // Sample SD
      }
   }
   public static class AssemblyInfo
   {
      public static DateTime GetLinkerTimestamp(string filePath)
      {
         const int peHeaderOffset = 60;
         const int linkerTimestampOffset = 8;

         byte[] buffer = new byte[2048];
         using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
         {
            stream.ReadExactly(buffer);
         }
         int headerOffset = BitConverter.ToInt32(buffer, peHeaderOffset);
         int timestamp = BitConverter.ToInt32(buffer, headerOffset + linkerTimestampOffset);
         DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
         return epoch.AddSeconds(timestamp).ToLocalTime();
      }
      public static DateTime GetCurrentAssemblyLinkerTimestamp()
      {
         string location = Assembly.GetExecutingAssembly().Location;
         return GetLinkerTimestamp(location);
      }
   }
}
