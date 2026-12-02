
using Microsoft.VisualBasic.Devices;
using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Windows.Devices.Sensors;
using Windows.Gaming.Input;
using Windows.Networking;
using static System.Windows.Forms.AxHost;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace PleasantvilleGame
{
   internal class GameLoadMgr
   {
      public static string theGamesDirectory = "";
      public static IMapItems theMapItems = new MapItems();
      //--------------------------------------------------
      public GameLoadMgr() { }
      //--------------------------------------------------
      public IGameInstance? OpenGame(string filename)
      {
         try
         {
            if (false == Directory.Exists(theGamesDirectory)) // create directory if does not exists
               Directory.CreateDirectory(theGamesDirectory);
            string filenamePlusFilepath = theGamesDirectory + filename;
            //-------------------------------------
            CultureInfo currentCulture = CultureInfo.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            IGameInstance? gi = ReadXmlGameInstance(filenamePlusFilepath);
            System.Threading.Thread.CurrentThread.CurrentCulture = currentCulture;
            //-------------------------------------
            if (null == gi)
            {
               Logger.Log(LogEnum.LE_ERROR, "Open_Game(): ReadXmlGameInstance() returned null for " + filename);
               return null;
            }
            Logger.Log(LogEnum.LE_GAME_INIT, "Open_Game(): gi=" + gi.ToString());
            return gi;
         }
         catch (Exception e)
         {
            Logger.Log(LogEnum.LE_ERROR, "Open_Game(): path=" + theGamesDirectory + " e =" + e.ToString());
            return new GameInstance();
         }
      }
      public bool SaveGame(IGameInstance gi, string filename)
      {
         try
         {
            if (false == Directory.Exists(theGamesDirectory)) // create directory if does not exists
               Directory.CreateDirectory(theGamesDirectory);
         }
         catch (Exception e)
         {
            Logger.Log(LogEnum.LE_ERROR, "Save_Game(): path=" + theGamesDirectory + " e=" + e.ToString());
            return false;
         }
         FileStream? writer = null;
         try
         {
            //--------------------------------------
            CultureInfo currentCulture = CultureInfo.CurrentCulture;
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            XmlDocument? aXmlDocument = CreateXmlGameInstance(gi); // create a new XML document
            System.Threading.Thread.CurrentThread.CurrentCulture = currentCulture;
            //--------------------------------------
            if (null == aXmlDocument)
            {
               Logger.Log(LogEnum.LE_ERROR, "Save_Game(): CreateXmlGameInstance() returned null for path=" + theGamesDirectory);
               return false;
            }
            string filenamePlusPath = theGamesDirectory + filename;
            if (true == File.Exists(filenamePlusPath))
               writer = new FileStream(filenamePlusPath, FileMode.Truncate, FileAccess.Write);
            else
               writer = new FileStream(filenamePlusPath, FileMode.OpenOrCreate, FileAccess.Write);
            XmlWriterSettings settings = new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true, NewLineOnAttributes = false };
            using (XmlWriter xmlWriter = XmlWriter.Create(writer, settings)) // For XmlWriter, it uses the stream that was created: writer.
            {
               aXmlDocument.Save(xmlWriter);
            }
         }
         catch (Exception ex)
         {
            Logger.Log(LogEnum.LE_ERROR, "Save_Game(): path=" + theGamesDirectory + " e =" + ex.ToString());
            System.Diagnostics.Debug.WriteLine(ex.ToString());
            return false;
         }
         finally
         {
            if( null != writer )
            {
               writer.Close();
               writer.Dispose();
            }
         }
         return true;
      }
      public IGameInstance? OpenGameFromFile()
      {
         try
         {
            if (false == Directory.Exists(theGamesDirectory)) // create directory if does not exists
               Directory.CreateDirectory(theGamesDirectory);
            Directory.SetCurrentDirectory(theGamesDirectory);
         }
         catch (Exception e)
         {
            Logger.Log(LogEnum.LE_ERROR, "Open_GameFromFile(): path=" + theGamesDirectory + " e=" + e.ToString());
            return null;
         }
         try
         {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog();
            dlg.InitialDirectory = theGamesDirectory;
            dlg.RestoreDirectory = true;
            dlg.Filter = "They've Invaded Pleasantville Games|*.tip";
            if (true == dlg.ShowDialog())
            {
               CultureInfo currentCulture = CultureInfo.CurrentCulture;
               System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
               IGameInstance? gi = ReadXmlGameInstance(dlg.FileName);
               System.Threading.Thread.CurrentThread.CurrentCulture = currentCulture;
               if (null == gi)
               {
                  Directory.SetCurrentDirectory(MainWindow.theAssemblyDirectory);
                  Logger.Log(LogEnum.LE_ERROR, "Open_GameFromFile(): ReadXmlGameInstance() returned null for " + dlg.FileName);
                  return null;
               }
               Logger.Log(LogEnum.LE_GAME_INIT, "Open_GameFromFile(): gi=" + gi.ToString());
               string? gamePath = Path.GetDirectoryName(dlg.FileName); // save off the directory user chosen
               if (null == gamePath)
               {
                  Directory.SetCurrentDirectory(MainWindow.theAssemblyDirectory);
                  Logger.Log(LogEnum.LE_ERROR, "Open_GameFromFile(): Path.GetDirectoryName() returned null for fn=" + dlg.FileName);
                  return null;
               }
               theGamesDirectory = gamePath;
               theGamesDirectory += "\\";
               Directory.SetCurrentDirectory(MainWindow.theAssemblyDirectory);
               return gi;
            }
         }
         catch (Exception e)
         {
            Logger.Log(LogEnum.LE_ERROR, "Open_GameFromFile(): path=" + theGamesDirectory + " e =" + e.ToString());
         }
         Directory.SetCurrentDirectory(MainWindow.theAssemblyDirectory);
         return null;
      }
      public bool SaveGameAsToFile(IGameInstance gi)
      {
         try
         {
            if (false == Directory.Exists(theGamesDirectory)) // create directory if does not exists
               Directory.CreateDirectory(theGamesDirectory);
         }
         catch (Exception e)
         {
            Logger.Log(LogEnum.LE_ERROR, "SaveGameAsToFile(): path=" + theGamesDirectory + " e=" + e.ToString());
            return false;
         }
         try
         {
            Microsoft.Win32.SaveFileDialog dlg = new Microsoft.Win32.SaveFileDialog();
            string filename = GetFileName(gi);
            dlg.FileName = filename;
            dlg.InitialDirectory = theGamesDirectory;
            dlg.RestoreDirectory = true;
            if (true == dlg.ShowDialog())
            {
               CultureInfo currentCulture = CultureInfo.CurrentCulture;
               System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
               XmlDocument? aXmlDocument = CreateXmlGameInstance(gi); // create a new XML document
               System.Threading.Thread.CurrentThread.CurrentCulture = currentCulture;
               if (null == aXmlDocument)
               {
                  Logger.Log(LogEnum.LE_ERROR, "SaveGameAsToFile(): CreateXmlGameInstance() returned null for path=" + theGamesDirectory);
                  return false;
               }
               using (FileStream writer = new FileStream(dlg.FileName, FileMode.OpenOrCreate, FileAccess.Write))
               {
                  XmlWriterSettings settings = new XmlWriterSettings { Indent = true, OmitXmlDeclaration = true, NewLineOnAttributes = false };
                  using (XmlWriter xmlWriter = XmlWriter.Create(writer, settings)) // For XmlWriter, it uses the stream that was created: writer.
                  {
                     aXmlDocument.Save(xmlWriter);
                  }
               }
               string? gamePath = Path.GetDirectoryName(dlg.FileName); // save off the directory user chosen
               if (null == gamePath)
               {
                  Logger.Log(LogEnum.LE_ERROR, "SaveGameAsToFile(): Path.GetDirectoryName() returned null for fn=" + dlg.FileName);
                  return false;
               }
               theGamesDirectory = gamePath; // save off the directory user chosen
               theGamesDirectory += "\\";
            }
         }
         catch (Exception ex)
         {
            Logger.Log(LogEnum.LE_ERROR, "SaveGameAsToFile(): path=" + theGamesDirectory + " e =" + ex.ToString());
            return false;
         }
         return true;
      }
      public bool ReadXmlTerritories(XmlReader reader, ITerritories territories) // initial loading of Territories.theTerritories
      {
         CultureInfo currentCulture = CultureInfo.CurrentCulture;
         System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
         try
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(Territories)=false");
               return false;
            }
            if (reader.Name != "Territories")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): Territories != (node=" + reader.Name + ")");
               return false;
            }
            //-----------------------------------------------------------------
            string? sCount = reader.GetAttribute("count");
            if (null == sCount)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): Territories.Count=null");
               return false;
            }
            int count = int.Parse(sCount);
            //-----------------------------------------------------------------
            for (int i = 0; i < count; ++i)
            {
               ITerritory territory = new Territory();
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(Territory)=false count=" + count.ToString() + " i=" + i.ToString());
                  return false;
               }
               if (reader.Name != "Territory")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): Territory != (node=" + reader.Name + ")");
                  return false;
               }
               string? tName = reader.GetAttribute("value");
               if (null == tName)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute() returned false");
                  return false;
               }
               territory.Name = tName;
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(Parent)=false tName=" + tName);
                  return false;
               }
               if (reader.Name != "CanvasName")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): Parent != (node=" + reader.Name + ")");
                  return false;
               }
               string? sAttribute = reader.GetAttribute("value");
               if (null == sAttribute)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(Parent)=null");
                  return false;
               }
               territory.CanvasName = sAttribute;
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(Subname)=false");
                  return false;
               }
               if (reader.Name != "Subname")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): Subname != (node=" + reader.Name + ")");
                  return false;
               }
               string? sAttribute1 = reader.GetAttribute("value");
               if (null == sAttribute1)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(Subname)=null");
                  return false;
               }
               territory.Subname = sAttribute1;
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(CenterPoint)=false");
                  return false;
               }
               if (reader.Name != "CenterPoint")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): CenterPoint != (node=" + reader.Name + ")");
                  return false;
               }
               string? sX = reader.GetAttribute("X");
               if (null == sX)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sX)=null");
                  return false;
               }
               territory.CenterPoint.X = double.Parse(sX);
               string? sY = reader.GetAttribute("Y");
               if (null == sY)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sX)=null");
                  return false;
               }
               territory.CenterPoint.Y = double.Parse(sY);
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(Points)=false");
                  return false;
               }
               if (reader.Name != "Points")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): Points != (node=" + reader.Name + ")");
                  return false;
               }
               string? sCount0 = reader.GetAttribute("count");
               if (null == sCount0)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sCount0)=null");
                  return false;
               }
               int count0 = int.Parse(sCount0);
               for (int i1 = 0; i1 < count0; ++i1)
               {
                  reader.Read();
                  if (false == reader.IsStartElement())
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(regionPoint)=false");
                     return false;
                  }
                  if (reader.Name != "regionPoint")
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): regionPoint != (node=" + reader.Name + ")");
                     return false;
                  }
                  string? sX1 = reader.GetAttribute("X");
                  if (null == sX1)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sX1)=null");
                     return false;
                  }
                  string? sY1 = reader.GetAttribute("Y");
                  if (null == sY1)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sY1)=null");
                     return false;
                  }
                  double x = double.Parse(sX1);
                  double y = double.Parse(sY1);
                  IMapPoint mp = new MapPoint(x, y);
                  territory.Points.Add(mp);
               }
               if (0 < count0)
                  reader.Read(); // get past </Points> tag
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(Adjacents)=false");
                  return false;
               }
               if (reader.Name != "Adjacents")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): Adjacents != (node=" + reader.Name + ")");
                  return false;
               }
               string? sCount3 = reader.GetAttribute("count");
               if (null == sCount3)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sCount3)=null");
                  return false;
               }
               int count3 = int.Parse(sCount3);
               for (int i3 = 0; i3 < count3; ++i3)
               {
                  reader.Read();
                  if (false == reader.IsStartElement())
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(adjacent)=false");
                     return false;
                  }
                  if (reader.Name != "adjacent")
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): adjacent != (node=" + reader.Name + ")");
                     return false;
                  }
                  string? sAdjacent = reader.GetAttribute("value");
                  if (null == sAdjacent)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sAdjacent)=null");
                     return false;
                  }
                  territory.Adjacents.Add(sAdjacent);
               }
               if (0 < count3)
                  reader.Read(); // get past </Adjacents> tag
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(Observations)=false");
                  return false;
               }
               if (reader.Name != "Observations")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): Observations != (node=" + reader.Name + ")");
                  return false;
               }
               string? sCount4 = reader.GetAttribute("count");
               if (null == sCount4)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sCount4)=null");
                  return false;
               }
               int count4 = int.Parse(sCount4);
               for (int i4 = 0; i4 < count4; ++i4)
               {
                  reader.Read();
                  if (false == reader.IsStartElement())
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(observtion)=false");
                     return false;
                  }
                  if (reader.Name != "observation")
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): observation != (node=" + reader.Name + ")");
                     return false;
                  }
                  string? skey = reader.GetAttribute("key");
                  if (null == skey)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(skey)=null");
                     return false;
                  }
                  string? sValue = reader.GetAttribute("value");
                  if (null == sValue)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sValue)=null");
                     return false;
                  }
                  territory.Observations[skey] = Double.Parse(sValue);
               }
               if (0 < count4)
                  reader.Read(); // get past </Observations> tag
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(ZebulonGuards)=false");
                  return false;
               }
               if (reader.Name != "ZebulonGuards")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): ZebulonGuards != (node=" + reader.Name + ")");
                  return false;
               }
               string? sCount5 = reader.GetAttribute("count");
               if (null == sCount5)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sCount5)=null");
                  return false;
               }
               int count5 = int.Parse(sCount5);
               for (int i5 = 0; i5 < count5; ++i5)
               {
                  reader.Read();
                  if (false == reader.IsStartElement())
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): IsStartElement(guard)=false for tName=" + tName);
                     return false;
                  }
                  if (reader.Name != "guard")
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): guard != (node=" + reader.Name + ")");
                     return false;
                  }
                  string? sGuard = reader.GetAttribute("value");
                  if (null == sGuard)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "ReadXml_Territories(): GetAttribute(sGuard)=null");
                     return false;
                  }
                  territory.ZebulonGuards.Add(sGuard);
               }
               if (0 < count5)
                  reader.Read(); // get past </ZebulonGuard> tag
               //--------------------------------------
               territories.Add(territory);
               reader.Read(); // get past </Territory> tag
            }
            if (0 < count)
               reader.Read(); // get past </Territories> tag
         }
         finally
         {
            System.Threading.Thread.CurrentThread.CurrentCulture = currentCulture;
         }
         System.Threading.Thread.CurrentThread.CurrentCulture = currentCulture;
         return true;
      }
      public bool CreateXmlTerritories(XmlDocument aXmlDocument, ITerritories territories) // initial creation of Territories.theTerritories during unit testing
      {
         CultureInfo currentCulture = CultureInfo.CurrentCulture;
         System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
         try
         {
            XmlNode? root = aXmlDocument.DocumentElement;
            if (null == root)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): root is null");
               return false;
            }
            XmlAttribute xmlAttribute = aXmlDocument.CreateAttribute("count");
            xmlAttribute.Value = territories.Count.ToString();
            if (null == root.Attributes)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): root.Attributes is null");
               return false;
            }
            root.Attributes.Append(xmlAttribute);
            //--------------------------------
            foreach (Territory t in territories)
            {
               XmlElement? terrElem = aXmlDocument.CreateElement("Territory");  // name of territory
               if (null == terrElem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(terrElem) returned null");
                  return false;
               }
               terrElem.SetAttribute("value", t.Name);
               XmlNode? territoryNode = root.AppendChild(terrElem);
               if (null == territoryNode)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(territoryNode) returned null");
                  return false;
               }
               //---------------------------------
               XmlElement? elem = aXmlDocument.CreateElement("CanvasName");
               if (null == elem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(terrElem) returned null");
                  return false;
               }
               elem.SetAttribute("value", t.CanvasName);
               XmlNode? node = territoryNode.AppendChild(elem);
               if (null == node)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(node) returned null");
                  return false;
               }
               //---------------------------------
               elem = aXmlDocument.CreateElement("Subname");
               if (null == elem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(terrElem) returned null");
                  return false;
               }
               elem.SetAttribute("value", t.Subname);
               node = territoryNode.AppendChild(elem);
               if (null == node)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(node) returned null");
                  return false;
               }
               //---------------------------------
               elem = aXmlDocument.CreateElement("CenterPoint");
               if (null == elem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(CenterPoint) returned null");
                  return false;
               }
               elem.SetAttribute("X", t.CenterPoint.X.ToString("0000.00"));
               elem.SetAttribute("Y", t.CenterPoint.Y.ToString("0000.00"));
               node = territoryNode.AppendChild(elem);
               if (null == node)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(node) returned null");
                  return false;
               }
               //---------------------------------
               XmlElement? elemPoints = aXmlDocument.CreateElement("Points");
               if (null == elemPoints)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(elemPoints) returned null");
                  return false;
               }
               elemPoints.SetAttribute("count", t.Points.Count.ToString());
               XmlNode? nodePoints = territoryNode.AppendChild(elemPoints);
               if (null == nodePoints)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(nodePoints) returned null");
                  return false;
               }
               //---------------------------------
               foreach (IMapPoint mp in t.Points)
               {
                  elem = aXmlDocument.CreateElement("regionPoint");
                  if (null == elem)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(terrElem) returned null");
                     return false;
                  }
                  elem.SetAttribute("X", mp.X.ToString("0000.00"));
                  elem.SetAttribute("Y", mp.Y.ToString("0000.00"));
                  node = nodePoints.AppendChild(elem);
                  if (null == node)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(node) returned null");
                     return false;
                  }
               }
               //-----------------------------------------------------------
               XmlElement? elemAdjacents = aXmlDocument.CreateElement("Adjacents");
               if (null == elemAdjacents)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(elemAdjacents) returned null");
                  return false;
               }
               elemAdjacents.SetAttribute("count", t.Adjacents.Count.ToString());
               XmlNode? nodeAdjacents = territoryNode.AppendChild(elemAdjacents);
               if (null == nodeAdjacents)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(nodeAdjacents) returned null");
                  return false;
               }
               foreach (string s in t.Adjacents)
               {
                  elem = aXmlDocument.CreateElement("adjacent");
                  if (null == elem)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(adjacent) returned null");
                     return false;
                  }
                  elem.SetAttribute("value", s);
                  node = nodeAdjacents.AppendChild(elem);
                  if (null == node)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(nodeAdjacents) returned null");
                     return false;
                  }
               }
               //-----------------------------------------------------------
               XmlElement? elemObservations = aXmlDocument.CreateElement("Observations");
               if (null == elemObservations)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(elemObservations) returned null");
                  return false;
               }
               elemObservations.SetAttribute("count", t.Observations.Count.ToString());
               XmlNode? nodeObservations= territoryNode.AppendChild(elemObservations);
               if (null == nodeObservations)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(nodeObservations) returned null");
                  return false;
               }
               foreach( var kvp in t.Observations )
               {
                  elem = aXmlDocument.CreateElement("observation");
                  if (null == elem)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(observation) returned null");
                     return false;
                  }
                  elem.SetAttribute("key", kvp.Key);
                  elem.SetAttribute("value", kvp.Value.ToString("0.0000"));
                  node = nodeObservations.AppendChild(elem);
                  if (null == node)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(nodeObservations) returned null");
                     return false;
                  }
               }
               //-----------------------------------------------------------
               XmlElement? elemGuards = aXmlDocument.CreateElement("ZebulonGuards");
               if (null == elemGuards)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(elemGuards) returned null");
                  return false;
               }
               elemGuards.SetAttribute("count", t.ZebulonGuards.Count.ToString());
               XmlNode? nodeGuards= territoryNode.AppendChild(elemGuards);
               if (null == nodeGuards)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(nodeGuards) returned null");
                  return false;
               }
               foreach (string s in t.ZebulonGuards)
               {
                  elem = aXmlDocument.CreateElement("guard");
                  if (null == elem)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): CreateElement(guard) returned null");
                     return false;
                  }
                  elem.SetAttribute("value", s);
                  node = nodeAdjacents.AppendChild(elem);
                  if (null == node)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CreateXml_Territories(): AppendChild(elemGuards) returned null");
                     return false;
                  }
               }
            }
         }
         finally
         {

         }
         return true;
      }
      public bool ReadXmlTownspeople(XmlReader reader, IMapItems townspeople)
      {
         CultureInfo currentCulture = CultureInfo.CurrentCulture;
         System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
         try
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): IsStartElement(Territories)=false");
               return false;
            }
            if (reader.Name != "Townspeople")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): Territories != (node=" + reader.Name + ")");
               return false;
            }
            //-----------------------------------------------------------------
            string? sCount = reader.GetAttribute("count");
            if (null == sCount)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): Territories.Count=null");
               return false;
            }
            int count = int.Parse(sCount);
            //-----------------------------------------------------------------
            for (int i = 0; i < count; ++i)
            {
               IMapItem townperson = new MapItem();
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): IsStartElement(Territory)=false count=" + count.ToString() + " i=" + i.ToString());
                  return false;
               }
               if (reader.Name != "Name")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): Name != (node=" + reader.Name + ")");
                  return false;
               }
               string? name = reader.GetAttribute("value");
               if (null == name)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): GetAttribute() returned false");
                  return false;
               }
               townperson.Name = name;
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): IsStartElement(Parent)=false for name=" + name);
                  return false;
               }
               if (reader.Name != "TopImageName")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): TopImageName != (node=" + reader.Name + ")");
                  return false;
               }
               string? sAttribute = reader.GetAttribute("value");
               if (null == sAttribute)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): GetAttribute(TopImageName)=null");
                  return false;
               }
               townperson.TopImageName = sAttribute;
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): IsStartElement(Subname)=false");
                  return false;
               }
               if (reader.Name != "BottomImageName")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): BottomImageName != (node=" + reader.Name + ")");
                  return false;
               }
               string? sAttribute1 = reader.GetAttribute("value");
               if (null == sAttribute1)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): GetAttribute(BottomImageName)=null");
                  return false;
               }
               townperson.BottomImageName = sAttribute1;
               //--------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): IsStartElement(Zoom)=false");
                  return false;
               }
               if (reader.Name != "Zoom")
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): Zoom != (node=" + reader.Name + ")");
                  return false;
               }
               string? sZoom = reader.GetAttribute("value");
               if (null == sZoom)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_Townspeople(): GetAttribute(Zoom)=null");
                  return false;
               }
               townperson.Zoom = double.Parse(sZoom);
               townspeople.Add(townperson);
               reader.Read(); // get past </Townsperson> tag
            }
            if (0 < count)
               reader.Read(); // get past </Townspeople> tag
         }
         finally
         {
            System.Threading.Thread.CurrentThread.CurrentCulture = currentCulture;
         }
         System.Threading.Thread.CurrentThread.CurrentCulture = currentCulture;
         return true;
      }
      public bool CreateXmlTownspeople(XmlDocument aXmlDocument, IMapItems townspersons) // initial creation of Territories.theTerritories during unit testing
      {
         CultureInfo currentCulture = CultureInfo.CurrentCulture;
         System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
         try
         {
            XmlNode? root = aXmlDocument.DocumentElement;
            if (null == root)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): root is null");
               return false;
            }
            XmlAttribute xmlAttribute = aXmlDocument.CreateAttribute("count");
            xmlAttribute.Value = townspersons.Count.ToString();
            if (null == root.Attributes)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): root.Attributes is null");
               return false;
            }
            root.Attributes.Append(xmlAttribute);
            //--------------------------------
            foreach (IMapItem mi in townspersons)
            {
               XmlElement? terrElem = aXmlDocument.CreateElement("MapItem");
               if (null == terrElem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): CreateElement(MapItem) returned null");
                  return false;
               }
               terrElem.SetAttribute("value", mi.Name);
               XmlNode? territoryNode = root.AppendChild(terrElem);
               if (null == territoryNode)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): AppendChild(territoryNode) returned null");
                  return false;
               }
               //---------------------------------
               XmlElement? elem = aXmlDocument.CreateElement("Territory");
               if (null == elem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): CreateElement(Territory) returned null");
                  return false;
               }
               elem.SetAttribute("value", mi.TerritoryCurrent.Name);
               XmlNode? node = territoryNode.AppendChild(elem);
               if (null == node)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): AppendChild(node) returned null");
                  return false;
               }
               //---------------------------------
               elem = aXmlDocument.CreateElement("Movement");
               if (null == elem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): CreateElement(Movement) returned null");
                  return false;
               }
               elem.SetAttribute("value", mi.Movement.ToString());
               node = territoryNode.AppendChild(elem);
               if (null == node)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): AppendChild(node) returned null");
                  return false;
               }
               //---------------------------------
               elem = aXmlDocument.CreateElement("Influence");
               if (null == elem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): CreateElement(Influence) returned null");
                  return false;
               }
               elem.SetAttribute("value", mi.Influence.ToString());
               node = territoryNode.AppendChild(elem);
               if (null == node)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): AppendChild(node) returned null");
                  return false;
               }
               //---------------------------------
               elem = aXmlDocument.CreateElement("Combat");
               if (null == elem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): CreateElement(Combat) returned null");
                  return false;
               }
               elem.SetAttribute("value", mi.Combat.ToString());
               node = territoryNode.AppendChild(elem);
               if (null == node)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_Townspeople(): AppendChild(node) returned null");
                  return false;
               }
            }
         }
         finally
         {

         }
         return true;
      }
      //--------------------------------------------------
      private int GetMajorVersion()
      {
         Assembly assembly = Assembly.GetExecutingAssembly();
         if (null == assembly)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXmlGameInstance(): Assembly.GetExecutingAssembly()=null");
            return -1;
         }
         Version? versionRunning = assembly.GetName().Version;
         if (null == versionRunning)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXmlGameInstance():  assembly.GetName().Version=null");
            return -1;
         }
         return versionRunning.Major;
      }
      private string GetFileName(IGameInstance gi)
      {
         Option optionTownSolo = gi.Options.Find("TownSolo");
         Option optionAlienSolo = gi.Options.Find("AlienSolo");
         Option optionTownHost = gi.Options.Find("TownHost");
         Option optionAlienClient = gi.Options.Find("AlienClient");
         StringBuilder sb = new StringBuilder();
         sb.Append(DateTime.Now.ToString("yyyyMMdd-HHmmss-"));
         if (true == optionTownSolo.IsEnabled)
            sb.Append("TownSolo-T");
         else if (true == optionAlienSolo.IsEnabled)
            sb.Append("AlienSolo-T");
         else if (true == optionTownHost.IsEnabled)
            sb.Append("TownHost-T");
         else if (true == optionAlienClient.IsEnabled)
            sb.Append("AlienClient-T");
         if (gi.GameTurn < 10)
            sb.Append("0");
         sb.Append(gi.GameTurn.ToString());
         switch (gi.GamePhase)
         {
            case GamePhase.GameSetup: sb.Append("-SETUP"); break;
            case GamePhase.RandomMovement: sb.Append("-RMOVE"); break;
            case GamePhase.AlienMovement: sb.Append("-AMOVE"); break;
            case GamePhase.TownspersonMovement: sb.Append("-TMOVE"); break;
            case GamePhase.Conversations: sb.Append("-CONV"); break;
            case GamePhase.Influences: sb.Append("-INF"); break;
            case GamePhase.Combats: sb.Append("-COMBAT"); break;
            case GamePhase.Iterrogations: sb.Append("-ITER"); break;
            case GamePhase.ImplantRemovals: sb.Append("-REMOVE"); break;
            case GamePhase.AlienTakeovers: sb.Append("-TAKEOVER"); break;
            case GamePhase.GameEnd: sb.Append("-END"); break;
            default: sb.Append("UNK"); break;
         }
         sb.Append(".tip");
         return sb.ToString();
      }
      private GameAction StringToGameAction(string sGameAction)
      {
         switch (sGameAction)
         {
            case "RemoveSplashScreen": return GameAction.RemoveSplashScreen;
            case "UpdateMainCanvas": return GameAction.UpdateMainCanvas;
            case "UpdateStatusBar": return GameAction.UpdateStatusBar;
            case "UpdateShowRegion": return GameAction.UpdateShowRegion;
            case "UpdateEventViewerDisplay": return GameAction.UpdateEventViewerDisplay;
            case "UpdateEventViewerActive": return GameAction.UpdateEventViewerActive;
            case "DieRollActionNone": return GameAction.DieRollActionNone;
            case "SkipTerritory": return GameAction.SkipTerritory;

            case "UpdateView": return GameAction.UpdateView;
            case "UpdateNewGame": return GameAction.UpdateNewGame;
            case "UpdateNewGameEnd": return GameAction.UpdateNewGameEnd;
            case "UpdateGameOptions": return GameAction.UpdateGameOptions;
            case "UpdateLoadingGame": return GameAction.UpdateLoadingGame;
            case "UpdateLoadingGameEnd": return GameAction.UpdateLoadingGameEnd;
            case "UpdateUndo": return GameAction.UpdateUndo;
            case "UpdateRecoverToFlashing": return GameAction.UpdateRecoverToFlashing;
            case "UpdateRecoverToPhaseBeg": return GameAction.UpdateRecoverToPhaseBeg;
            case "UpdateRecoverToCheckPoint": return GameAction.UpdateRecoverToCheckPoint;
            case "UpdateScatterStack": return GameAction.UpdateScatterStack;
            case "UpdateRotateStack": return GameAction.UpdateRotateStack;
            case "UpdateShowFeat": return GameAction.UpdateShowFeat;
            case "UpdateShowFeatEnd": return GameAction.UpdateShowFeatEnd;

            case "ShowRuleListingDialog": return GameAction.ShowRuleListingDialog;
            case "ShowEventListingDialog": return GameAction.ShowEventListingDialog;
            case "ShowTableListing": return GameAction.ShowTableListing;
            case "ShowCharacterDescription": return GameAction.ShowCharacterDescription;
            case "ShowGameFeatsDialog": return GameAction.ShowGameFeatsDialog;
            case "ShowReportErrorDialog": return GameAction.ShowReportErrorDialog;
            case "ShowAboutDialog": return GameAction.ShowAboutDialog;
            case "ShowZebulonGuesses": return GameAction.ShowZebulonGuesses;

            case "GameSetupHostGame": return GameAction.GameSetupHostGame;
            case "GameSetupJoinGame": return GameAction.GameSetupJoinGame;
            case "GameSetupPlayAlien": return GameAction.GameSetupPlayAlien;
            case "GameSetupPlayTownsperson": return GameAction.GameSetupPlayTownsperson;
            case "GameSetupStartingTownsplayerSetRoll": return GameAction.GameSetupStartingTownsplayerSetRoll;
            case "GameSetupStartingTownsplayerSet": return GameAction.GameSetupStartingTownsplayerSet;
            case "GameSetupStartingAlienSetRoll": return GameAction.GameSetupStartingAlienSetRoll;
            case "GameSetupStartingAlienSet": return GameAction.GameSetupStartingAlienSet;
            case "GameSetupShowMap": return GameAction.GameSetupShowMap;
            case "GameSetupRandomMovementSetup": return GameAction.GameSetupRandomMovementSetup;

            case "RandomMovementStartTowns": return GameAction.RandomMovementStartTowns;
            case "RandomMovementTownsShow": return GameAction.RandomMovementTownsShow;
            case "RandomMovementStartAlien": return GameAction.RandomMovementStartAlien;
            case "RandomMovementConfirmAlien": return GameAction.RandomMovementConfirmAlien;
            case "RandomMovementTownAck": return GameAction.RandomMovementTownAck;

            case "AlienMovementTownsShow": return GameAction.AlienMovementTownsShow;
            case "AlienMovementTownsAck": return GameAction.AlienMovementTownsAck;

            case "TownMovementTownPerforms": return GameAction.TownMovementTownPerforms;
            case "TownMovementOverstack": return GameAction.TownMovementOverstack;
            case "TownMovementTownCompletes": return GameAction.TownMovementTownCompletes;

            case "ConversationsSelect": return GameAction.ConversationsSelect;
            case "ConversationsRoll": return GameAction.ConversationsRoll;
            case "ConversationsFinish": return GameAction.ConversationsFinish;

            case "InfluencesSelect": return GameAction.InfluencesSelect;
            case "InfluencesRoll": return GameAction.InfluencesRoll;
            case "InfluencesFinish": return GameAction.InfluencesFinish;

            case "CombatsSelect": return GameAction.CombatsSelect;
            case "CombatsRoll": return GameAction.CombatsRoll;
            case "CombatAttackerWin": return GameAction.CombatAttackerWin;
            case "CombatDefenderWin": return GameAction.CombatDefenderWin;
            case "CombatAlienFlee": return GameAction.CombatAlienFlee;
            case "CombatTownFlee": return GameAction.CombatTownFlee;
            case "CombatShowFleeMove": return GameAction.CombatShowFleeMove;
            case "CombatsRetreatStart": return GameAction.CombatsRetreatStart;
            case "CombatsRetreatShow": return GameAction.CombatsRetreatShow;
            case "CombatsFinish": return GameAction.CombatsFinish;

            case "InterrogationsSelect": return GameAction.InterrogationsSelect;
            case "InterrogationsPerform": return GameAction.InterrogationsPerform;
            case "InterrogationsGuess": return GameAction.InterrogationsGuess;
            case "InterrogationsFinish": return GameAction.InterrogationsFinish;

            case "ImplantRemovalsSelect": return GameAction.ImplantRemovalsSelect;
            case "ImplantRemovalsRoll": return GameAction.ImplantRemovalsRoll;
            case "ImplantRemovalsFinish": return GameAction.ImplantRemovalsFinish;

            case "AlienTakeoversShow": return GameAction.AlienTakeoversShow;
            case "AlienTakeoversFinish": return GameAction.AlienTakeoversFinish;

            case "UnitTestStart": return GameAction.UnitTestStart;
            case "UnitTestCommand": return GameAction.UnitTestCommand;
            case "UnitTestNext": return GameAction.UnitTestNext;
            case "UnitTestTest": return GameAction.UnitTestTest;
            case "UnitTestCleanup": return GameAction.UnitTestCleanup;

            case "EndGameWin": return GameAction.EndGameWin;
            case "EndGameLose": return GameAction.EndGameLose;
            case "EndGameShowFeats": return GameAction.EndGameShowFeats;
            case "EndGameShowStats": return GameAction.EndGameShowStats;
            case "EndGameExit": return GameAction.EndGameExit;

            default: Logger.Log(LogEnum.LE_ERROR, " String_ToGameAction(): reached default sGameAction=" + sGameAction); return GameAction.Error;
         }
      }
      //--------------------------------------------------
      private IGameInstance? ReadXmlGameInstance(string filename)
      {
         IGameInstance gi = new GameInstance();
         IMapItems mapItems1 = new MapItems();
         ITerritories territories = new Territories();
         XmlTextReader? reader = null;
         try
         {
            // Load the reader with the data file and ignore all white space nodes.
            reader = new XmlTextReader(filename) { WhitespaceHandling = WhitespaceHandling.None };
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(GameInstance) returned false");
               return null;
            }
            if (reader.Name != "GameInstance")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): first node is not GameInstance");
               return null;
            }
            //----------------------------------------------
            if (false == ReadXmlListingMapItems(reader))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): ReadXmlListingMapItems() returned false");
               return null;
            }
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(Version) returned false");
               return null;
            }
            if (reader.Name != "Version")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Version != (node=" + reader.Name + ")");
               return null;
            }
            string? sVersion = reader.GetAttribute("value");
            if (null == sVersion)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): version=null");
               return null;
            }
            int version = int.Parse(sVersion);
            if (version != GetMajorVersion())
            {
               System.Windows.MessageBox.Show("Unable to open due to version mismatch. File v" + version + " does not match running v" + GetMajorVersion() + ".");
               return null;
            }
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(Guid) returned false");
               return null;
            }
            if (reader.Name != "Guid")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Guid != (node=" + reader.Name + ")");
               return null;
            }
            string? sGuid = reader.GetAttribute("value");
            if (null == sGuid)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): sGuid=null");
               return null;
            }
            gi.GameGuid = Guid.Parse(sGuid);
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(EventActive) returned false");
               return null;
            }
            if (reader.Name != "EventActive")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): EventActive != (node=" + reader.Name + ")");
               return null;
            }
            string? sEventActive = reader.GetAttribute("value");
            if (null == sEventActive)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): sEventActive=null");
               return null;
            }
            gi.EventActive = sEventActive;
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(EventDisplayed) returned false");
               return null;
            }
            if (reader.Name != "EventDisplayed")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): EventDisplayed != (node=" + reader.Name + ")");
               return null;
            }
            string? sEventDisplayed = reader.GetAttribute("value");
            if (null == sEventDisplayed)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): sEventDisplayed=null");
               return null;
            }
            gi.EventDisplayed = sEventDisplayed;
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(GameTurn) returned false");
               return null;
            }
            if (reader.Name != "GameTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): GameTurn != (node=" + reader.Name + ")");
               return null;
            }
            string? sGameTurn = reader.GetAttribute("value");
            if (null == sGameTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): sGameTurn=null");
               return null;
            }
            gi.GameTurn = Int32.Parse(sGameTurn);
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(GamePhase) returned false");
               return null;
            }
            if (reader.Name != "GamePhase")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): GamePhase != (node=" + reader.Name + ")");
               return null;
            }
            string? sGamePhase = reader.GetAttribute("value");
            if (null == sGamePhase)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): sGamePhase=null");
               return null;
            }
            switch (sGamePhase)
            {
               case "GameSetup": gi.GamePhase = GamePhase.GameSetup; break;
               case "RandomMovement": gi.GamePhase = GamePhase.RandomMovement; break;
               case "AlienMovement": gi.GamePhase = GamePhase.AlienMovement; break;
               case "TownspersonMovement": gi.GamePhase = GamePhase.TownspersonMovement; break;
               case "Conversations": gi.GamePhase = GamePhase.Conversations; break;
               case "Influences": gi.GamePhase = GamePhase.Influences; break;
               case "Combats": gi.GamePhase = GamePhase.Combats; break;
               case "Iterrogations": gi.GamePhase = GamePhase.Iterrogations; break;
               case "ImplantRemovals": gi.GamePhase = GamePhase.ImplantRemovals; break;
               case "AlienTakeovers": gi.GamePhase = GamePhase.AlienTakeovers; break;
               case "GameEnd": gi.GamePhase = GamePhase.GameEnd; break;
               default:
                  Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): reached default with sGamePhase=" + sGamePhase);
                  return null;
            }
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(EndGameReason) returned false");
               return null;
            }
            if (reader.Name != "EndGameReason")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): EndGameReason != (node=" + reader.Name + ")");
               return null;
            }
            string? sEndGameReason = reader.GetAttribute("value");
            if (null == sEndGameReason)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): sEndGameReason=null");
               return null;
            }
            gi.EndGameReason = sEndGameReason;
            //----------------------------------------------
            gi.Options.Clear();
            if (false == ReadXmlOptions(reader, gi.Options))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlOptions() returned false");
               return null;
            }
            //----------------------------------------------
            gi.Statistics.Clear();
            if (false == ReadXmlGameStatistics(reader, gi.Statistics))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlGameStatistics() returned false");
               return null;
            }
            //----------------------------------------------
            gi.GameCommands.Clear();
            if (false == ReadXmlGameCommands(reader, gi.GameCommands))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlGameCommands() returned false");
               return null;
            }
            //==============================================
            IPlayerAlien? player = null;
            if (false == ReadXmlAlienPlayer(reader, ref player))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlAlienPlayer() returned false");
               return null;
            }
            if( null == player )
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlAlienPlayer() returned null for player");
               return null;
            }
            gi.PlayerAlien = player;
            //----------------------------------------------
            if (false == ReadXmlTownPlayer(reader, gi.PlayerTown))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlTownPlayer() returned false");
               return null;
            }
            //----------------------------------------------
            gi.RandomMoves.Clear();
            if (false == ReadXmlRandomMoves(reader, gi.RandomMoves))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlRandomMoves() returned false");
               return null;
            }
            //----------------------------------------------
            gi.Takeovers.Clear();
            if (false == ReadXmlAlienTakeovers(reader, gi.Takeovers))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): ReadXml_AlienTakeovers() returned false");
               return null;
            }
            //----------------------------------------------
            gi.MapItemMoves.Clear();
            if (false == ReadXmlMapItemMoves(reader, gi.MapItemMoves))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): ReadXml_MapItemMoves() returned false");
               return null;
            }
            //----------------------------------------------
            gi.Stacks.Clear();
            if (false == ReadXmlStacks(reader, gi.Stacks, "Stacks"))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): ReadXml_Stacks() returned false");
               return null;
            }
            Logger.Log(LogEnum.LE_GAME_INIT, "ReadXml_GameInstance(): ReadXmlStacks() returned stacks=" + gi.Stacks.ToString());
            //----------------------------------------------
            gi.SelectedStack = null;
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): IsStartElement(SelectedStack) returned false");
               return null;
            }
            if (reader.Name != "SelectedStack")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): SelectedStack != (node=" + reader.Name + ")");
               return null;
            }
            string? sTerritory = reader.GetAttribute("value");
            if (null == sTerritory)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): sTerritory=null");
               return null;
            }
            if( "Null" != sTerritory )
               gi.SelectedStack = gi.Stacks.Find(sTerritory); // This might be null if there is no stack -- MapItem moved
            //----------------------------------------------
            gi.ZebulonTerritories.Clear();
            if (false == ReadXmlTerritories(reader, gi.ZebulonTerritories, "ZebulonTerritories"))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlTerritories(ZebulonTerritories) returned false");
               return null;
            }
            //----------------------------------------------
            gi.SelectedTerritories.Clear();
            if (false == ReadXmlTerritories(reader, gi.SelectedTerritories, "SelectedTerritories"))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlTerritories(SelectedTerritories) returned false");
               return null;
            }
            //----------------------------------------------
            ITerritory? t1 = null;
            if (false == ReadXmlTerritory(reader, ref t1))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlTerritory(SelectedTerritory) returned false");
               return null;
            }
            gi.SelectedTerritory = t1;
            //----------------------------------------------
            gi.SelectedMapItems.Clear();
            if (false == ReadXmlMapItems(reader, gi.SelectedMapItems, "SelectedMapItems"))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): ReadXml_MapItems() returned false for SelectedMapItems");
               return null;
            }
            //----------------------------------------------
            gi.DeadPeople.Clear();
            if (false == ReadXmlMapItems(reader, gi.DeadPeople, "DeadPeople"))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): ReadXml_MapItems() returned false for DeadPeople");
               return null;
            }
            //----------------------------------------------
            IMapItem? mi = null;
            if (false == ReadXmlMapItem(reader, ref mi))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): ReadXml_MapItem() returned false for gi.Zebulon");
               return null;
            }
            if( null == mi )
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): ReadXml_MapItem() returned null for gi.Zebulon");
               return null;
            }
            gi.Zebulon = mi;
            //----------------------------------------------
            if (false == ReadXmlMapItemCombat(reader, gi.MapItemCombat))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance(): Read_XmlMapItemCombat() returned false");
               return null;
            }
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): IsStartElement(NumTownGuessesForZebulonLocation) returned false");
               return null;
            }
            if (reader.Name != "NumTownGuessesForZebulonLocation")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): NumTownGuessesForZebulonLocation != (node=" + reader.Name + ")");
               return null;
            }
            string? sNumTownGuessesForZebulonLocation = reader.GetAttribute("value");
            if (null == sNumTownGuessesForZebulonLocation)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): sNumTownGuessesForZebulonLocation=null");
               return null;
            }
            gi.NumTownGuessesForZebulonLocation = Int32.Parse(sNumTownGuessesForZebulonLocation);
            //----------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): IsStartElement(IsAlienAckedRandomMovement) returned false");
               return null;
            }
            if (reader.Name != "IsAlienAckedRandomMovement")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): IsAlienAckedRandomMovement != (node=" + reader.Name + ")");
               return null;
            }
            string? sIsAlienAckedRandomMovement = reader.GetAttribute("value");
            if (null == sIsAlienAckedRandomMovement)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): sIsAlienAckedRandomMovement=null");
               return null;
            }
            gi.IsAlienAckedRandomMovement = Boolean.Parse(sIsAlienAckedRandomMovement);
            return gi;
         } // try
         //==========================================
         catch (Exception e)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_GameInstance():\n" + e.ToString());
            return null;
         }
         finally
         {
            if (reader != null)
               reader.Close();
         }
      }
      private bool ReadXmlListingMapItems(XmlReader reader)
      {
         theMapItems.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsStartElement(MapItems)=null");
            return false;
         }
         if (reader.Name != "MapItems")
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): MapItems != (node=" + reader.Name + ")");
            return false;
         }
         string? sNumber = reader.GetAttribute("count");
         if (null == sNumber)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): Count=null");
            return false;
         }
         int number = int.Parse(sNumber);
         //=================================
         for (int i = 0; i < number; ++i)
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(Name) = false");
               return false;
            }
            if (reader.Name != "MapItem")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): Name != (node=" + reader.Name + ")");
               return false;
            }
            string? sName = reader.GetAttribute("value");
            if (null == sName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sName=null");
               return false;
            }
            IMapItem mi = new MapItem(sName);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(TopImageName) = false");
               return false;
            }
            if (reader.Name != "TopImageName")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): TopImageName != (node=" + reader.Name + ")");
               return false;
            }
            string? sTopImageName = reader.GetAttribute("value");
            if (null == sTopImageName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sTopImageName=null");
               return false;
            }
            mi.TopImageName = sTopImageName;
            MapItem.theMapImages.GetBitmapImage(sTopImageName); // map images should be loaded in memory for MapItem already created
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(BottomImageName) = false");
               return false;
            }
            if (reader.Name != "BottomImageName")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): BottomImageName != (node=" + reader.Name + ")");
               return false;
            }
            string? sBottomImageName = reader.GetAttribute("value");
            if (null == sBottomImageName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): BottomImageName=null");
               return false;
            }
            mi.BottomImageName = sBottomImageName;
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(OverlayImageName) = false");
               return false;
            }
            if (reader.Name != "OverlayImageName")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): OverlayImageName != (node=" + reader.Name + ")");
               return false;
            }
            string? sOverlayImageName = reader.GetAttribute("value");
            if (null == sOverlayImageName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sOverlayImageName=null");
               return false;
            }
            mi.OverlayImageName = sOverlayImageName;
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(Zoom) = false");
               return false;
            }
            if (reader.Name != "Zoom")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): Zoom != (node=" + reader.Name + ")");
               return false;
            }
            string? sZoom = reader.GetAttribute("value");
            if (null == sZoom)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sZoom=null");
               return false;
            }
            mi.Zoom = Convert.ToDouble(sZoom);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsMoved) = false");
               return false;
            }
            if (reader.Name != "IsMoved")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsMoved != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsMoved = reader.GetAttribute("value");
            if (null == sIsMoved)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsMoved=null");
               return false;
            }
            mi.IsMoved = Convert.ToBoolean(sIsMoved);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsKilled) = false");
               return false;
            }
            if (reader.Name != "IsKilled")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsKilled != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsKilled = reader.GetAttribute("value");
            if (null == sIsKilled)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsKilled=null");
               return false;
            }
            mi.IsKilled = Convert.ToBoolean(sIsKilled);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(LocationX) = false");
               return false;
            }
            if (reader.Name != "LocationX")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): LocationX != (node=" + reader.Name + ")");
               return false;
            }
            string? sLocationX = reader.GetAttribute("value");
            if (null == sLocationX)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sLocationX=null");
               return false;
            }
            double x = Convert.ToDouble(sLocationX);
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(LocationY) = false");
               return false;
            }
            if (reader.Name != "LocationY")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): LocationY != (node=" + reader.Name + ")");
               return false;
            }
            string? sLocationY = reader.GetAttribute("value");
            if (null == sLocationY)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sLocationY=null");
               return false;
            }
            double y = Convert.ToDouble(sLocationY);
            mi.Location = new MapPoint(x, y);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(TerritoryCurrent) = false");
               return false;
            }
            if (reader.Name != "TerritoryCurrent")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): TerritoryCurrent != (node=" + reader.Name + ")");
               return false;
            }
            string? sTerritoryCurrentName = reader.GetAttribute("value");
            if (null == sTerritoryCurrentName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sTerritoryCurrentName=null");
               return false;
            }
            string? sTerritoryCurrentType = reader.GetAttribute("type");
            if (null == sTerritoryCurrentType)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sTerritoryCurrentType=null");
               return false;
            }
            if ("Offboard" == sTerritoryCurrentName)
            {
               mi.TerritoryCurrent = new Territory();
            }
            else
            {
               ITerritory? tCurrent = Territories.theTerritories.Find(sTerritoryCurrentName, sTerritoryCurrentType);
               if (null == tCurrent)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): tCurrent=null for sTerritoryCurrentName=" + sTerritoryCurrentName + " sTerritoryCurrentType=" + sTerritoryCurrentType);
                  return false;
               }
               mi.TerritoryCurrent = tCurrent;
            }
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(TerritoryStarting) = false");
               return false;
            }
            if (reader.Name != "TerritoryStarting")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): TerritoryStarting != (node=" + reader.Name + ")");
               return false;
            }
            string? sTerritoryStartingName = reader.GetAttribute("value");
            string? sTerritoryStartingType = reader.GetAttribute("type");
            if (null == sTerritoryStartingName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sTerritoryStartingName=null");
               return false;
            }
            if (null == sTerritoryStartingType)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sTerritoryStartingType=null");
               return false;
            }
            if ("Offboard" == sTerritoryStartingName)
            {
               mi.TerritoryStarting = mi.TerritoryCurrent;
            }
            else
            {
               ITerritory? tStart = Territories.theTerritories.Find(sTerritoryStartingName, sTerritoryStartingType);
               if (null == tStart)
               {
                  Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): tStart=null for sTerritoryStartingName=" + sTerritoryStartingName + " sTerritoryStartingType=" + sTerritoryStartingType);
                  return false;
               }
               mi.TerritoryStarting = tStart;
            }
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(Combat) = false");
               return false;
            }
            if (reader.Name != "Combat")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): Combat != (node=" + reader.Name + ")");
               return false;
            }
            string? sCombat = reader.GetAttribute("value");
            if (null == sCombat)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sCombat=null");
               return false;
            }
            mi.Combat = Convert.ToInt32(sCombat);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(Influence) = false");
               return false;
            }
            if (reader.Name != "Influence")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): Influence != (node=" + reader.Name + ")");
               return false;
            }
            string? sInfluence = reader.GetAttribute("value");
            if (null == sInfluence)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): Influence=null");
               return false;
            }
            mi.Influence = Convert.ToInt32(sInfluence);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(Movement) = false");
               return false;
            }
            if (reader.Name != "Movement")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): Movement != (node=" + reader.Name + ")");
               return false;
            }
            string? sMovement = reader.GetAttribute("value");
            if (null == sMovement)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): Movement=null");
               return false;
            }
            mi.Movement = Convert.ToInt32(sMovement);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(MovementOriginal) = false");
               return false;
            }
            if (reader.Name != "MovementOriginal")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): MovementOriginal != (node=" + reader.Name + ")");
               return false;
            }
            string? sMovementOriginal = reader.GetAttribute("value");
            if (null == sMovementOriginal)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): MovementOriginal=null");
               return false;
            }
            mi.MovementOriginal = Convert.ToInt32(sMovementOriginal);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(MovementUsed) = false");
               return false;
            }
            if (reader.Name != "MovementUsed")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): MovementUsed != (node=" + reader.Name + ")");
               return false;
            }
            string? sMovementUsed = reader.GetAttribute("value");
            if (null == sMovementUsed)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): MovementUsed=null");
               return false;
            }
            mi.MovementUsed = Convert.ToInt32(sMovementUsed);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsKnockedout) = false");
               return false;
            }
            if (reader.Name != "IsKnockedout")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsKnockedout != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsKnockedout = reader.GetAttribute("value");
            if (null == sIsKnockedout)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsKnockedout=null");
               return false;
            }
            mi.IsKnockedout = Convert.ToBoolean(sIsKnockedout);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsKnockedoutThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsKnockedoutThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsKnockedoutThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsKnockedoutThisTurn = reader.GetAttribute("value");
            if (null == sIsKnockedoutThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsKnockedoutThisTurn=null");
               return false;
            }
            mi.IsKnockedoutThisTurn = Convert.ToBoolean(sIsKnockedoutThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsAlienUnknown) = false");
               return false;
            }
            if (reader.Name != "IsAlienUnknown")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsAlienUnknown != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsAlienUnknown = reader.GetAttribute("value");
            if (null == sIsAlienUnknown)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsAlienUnknown=null");
               return false;
            }
            mi.IsAlienUnknown = Convert.ToBoolean(sIsAlienUnknown);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsAlienKnown) = false");
               return false;
            }
            if (reader.Name != "IsAlienKnown")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsAlienKnown != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsAlienKnown = reader.GetAttribute("value");
            if (null == sIsAlienKnown)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsAlienKnown=null");
               return false;
            }
            mi.IsAlienKnown = Convert.ToBoolean(sIsAlienKnown);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsControlled) = false");
               return false;
            }
            if (reader.Name != "IsControlled")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsControlled != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsControlled = reader.GetAttribute("value");
            if (null == sIsControlled)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsControlled=null");
               return false;
            }
            mi.IsControlled = Convert.ToBoolean(sIsControlled);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsImplantHeld) = false");
               return false;
            }
            if (reader.Name != "IsImplantHeld")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsImplantHeld != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsImplantHeld = reader.GetAttribute("value");
            if (null == sIsImplantHeld)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsImplantHeld=null");
               return false;
            }
            mi.IsImplantHeld = Convert.ToBoolean(sIsImplantHeld);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsImplantRemovalAttempt) = false");
               return false;
            }
            if (reader.Name != "IsImplantRemovalAttempt")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsImplantRemovalAttempt != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsImplantRemovalAttempt = reader.GetAttribute("value");
            if (null == sIsImplantRemovalAttempt)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsImplantRemovalAttempt=null");
               return false;
            }
            mi.IsImplantRemovalAttempt = Convert.ToBoolean(sIsImplantRemovalAttempt);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsInterrogated) = false");
               return false;
            }
            if (reader.Name != "IsInterrogated")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsInterrogated != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsInterrogated = reader.GetAttribute("value");
            if (null == sIsInterrogated)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsInterrogated=null");
               return false;
            }
            mi.IsInterrogated = Convert.ToBoolean(sIsInterrogated);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsSkeptical) = false");
               return false;
            }
            if (reader.Name != "IsSkeptical")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsSkeptical != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsSkeptical = reader.GetAttribute("value");
            if (null == sIsSkeptical)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsSkeptical=null");
               return false;
            }
            mi.IsSkeptical = Convert.ToBoolean(sIsSkeptical);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsStunned) = false");
               return false;
            }
            if (reader.Name != "IsStunned")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsStunned != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsStunned = reader.GetAttribute("value");
            if (null == sIsStunned)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsStunned=null");
               return false;
            }
            mi.IsStunned = Convert.ToBoolean(sIsStunned);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsStunnedThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsStunnedThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsStunnedThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsStunnedThisTurn = reader.GetAttribute("value");
            if (null == sIsStunnedThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsStunnedThisTurn=null");
               return false;
            }
            mi.IsStunnedThisTurn = Convert.ToBoolean(sIsStunnedThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsSurrendered) = false");
               return false;
            }
            if (reader.Name != "IsSurrendered")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsSurrendered != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsSurrendered = reader.GetAttribute("value");
            if (null == sIsSurrendered)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsSurrendered=null");
               return false;
            }
            mi.IsSurrendered = Convert.ToBoolean(sIsSurrendered);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsTiedUp) = false");
               return false;
            }
            if (reader.Name != "IsTiedUp")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsTiedUp != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsTiedUp = reader.GetAttribute("value");
            if (null == sIsTiedUp)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsTiedUp=null");
               return false;
            }
            mi.IsTiedUp = Convert.ToBoolean(sIsTiedUp);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsWary) = false");
               return false;
            }
            if (reader.Name != "IsWary")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsWary != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsWary = reader.GetAttribute("value");
            if (null == sIsWary)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsWary=null");
               return false;
            }
            mi.IsWary = Convert.ToBoolean(sIsWary);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsMovingThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsMovingThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsMovingThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsMovingThisTurn = reader.GetAttribute("value");
            if (null == sIsMovingThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsMovingThisTurn=null");
               return false;
            }
            mi.IsMovingThisTurn = Convert.ToBoolean(sIsMovingThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsConversedThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsConversedThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsConversedThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsConversedThisTurn = reader.GetAttribute("value");
            if (null == sIsConversedThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsConversedThisTurn=null");
               return false;
            }
            mi.IsConversedThisTurn = Convert.ToBoolean(sIsConversedThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsInfluencedThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsInfluencedThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsInfluencedThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsInfluencedThisTurn = reader.GetAttribute("value");
            if (null == sIsInfluencedThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsInfluencedThisTurn=null");
               return false;
            }
            mi.IsInfluencedThisTurn = Convert.ToBoolean(sIsInfluencedThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsCombatThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsCombatThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsCombatThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsCombatThisTurn = reader.GetAttribute("value");
            if (null == sIsCombatThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsCombatThisTurn=null");
               return false;
            }
            mi.IsCombatThisTurn = Convert.ToBoolean(sIsCombatThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsImplantRemovalAttemptThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsImplantRemovalAttemptThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsImplantRemovalAttemptThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsImplantRemovalAttemptThisTurn = reader.GetAttribute("value");
            if (null == sIsImplantRemovalAttemptThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsImplantRemovalAttemptThisTurn=null");
               return false;
            }
            mi.IsImplantRemovalAttemptThisTurn = Convert.ToBoolean(sIsImplantRemovalAttemptThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsObserveThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsObserveThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsObserveThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsObserveThisTurn = reader.GetAttribute("value");
            if (null == sIsObserveThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsObservedThisTurn=null");
               return false;
            }
            mi.IsObserveThisTurn = Convert.ToBoolean(sIsObserveThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsObservedThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsObservedThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsObservedThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsObservedThisTurn = reader.GetAttribute("value");
            if (null == sIsObservedThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): sIsObservedThisTurn=null");
               return false;
            }
            mi.IsObservedThisTurn = Convert.ToBoolean(sIsObservedThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsTakenOverThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsTakenOverThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsTakenOverThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsTakenOverThisTurn = reader.GetAttribute("value");
            if (null == sIsTakenOverThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsTakenOverThisTurn=null");
               return false;
            }
            mi.IsTakenOverThisTurn = Convert.ToBoolean(sIsTakenOverThisTurn);
            //---------------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): reader.IsStartElement(IsSkepticalWhenTurningWaryThisTurn) = false");
               return false;
            }
            if (reader.Name != "IsSkepticalWhenTurningWaryThisTurn")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsSkepticalWhenTurningWaryThisTurn != (node=" + reader.Name + ")");
               return false;
            }
            string? sIsSkepticalWhenTurningWaryThisTurn = reader.GetAttribute("value");
            if (null == sIsSkepticalWhenTurningWaryThisTurn)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlListingMapItems(): IsSkepticalWhenTurningWaryThisTurn=null");
               return false;
            }
            mi.IsSkepticalWhenTurningWaryThisTurn = Convert.ToBoolean(sIsSkepticalWhenTurningWaryThisTurn);
            //---------------------------------------------
            reader.Read(); // get past </MapItem>
            theMapItems.Add(mi);
         }
         if (0 < number)
            reader.Read(); // get past </MapItems>
         return true;
      }
      private bool ReadXmlOptions(XmlReader reader, Options options)
      {
         options.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlOptions(): reader.IsStartElement(Options) = false");
            return false;
         }
         if (reader.Name != "Options")
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlOptions(): Options != (node=" + reader.Name + ")");
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlOptions(): Count=null");
            return false;
         }
         //-------------------------------------
         int count = int.Parse(sCount);
         for (int i = 0; i < count; ++i)
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlOptions(): IsStartElement(Option) returned false");
               return false;
            }
            if (reader.Name != "Option")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlOptions(): Option != " + reader.Name);
               return false;
            }
            string? name = reader.GetAttribute("Name");
            if (name == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlOptions(): Name=null");
               return false;
            }
            string? sEnabled = reader.GetAttribute("IsEnabled");
            if (sEnabled == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlOptions(): IsEnabled=null");
               return false;
            }
            bool isEnabled = bool.Parse(sEnabled);
            Option option = new Option(name, isEnabled);
            options.Add(option);
         }
         if (0 < count)
            reader.Read(); // get past </Options>
         return true;
      }
      private bool ReadXmlGameStatistics(XmlReader reader, GameStatistics statistics)
      {
         statistics.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameStatistics(): reader.IsStartElement(GameStatistics) = false");
            return false;
         }
         if (reader.Name != "GameStatistics")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameStatistics(): GameStatistics != (node=" + reader.Name + ")");
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameStatistics(): Count=null");
            return false;
         }
         //-------------------------------------
         int count = int.Parse(sCount);
         for (int i = 0; i < count; ++i)
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameStatistics(): IsStartElement(GameStatistic) returned false");
               return false;
            }
            if (reader.Name != "GameStatistic")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameStatistics(): GameStatistic != " + reader.Name);
               return false;
            }
            string? key = reader.GetAttribute("Key");
            if (key == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameStatistics(): key=null");
               return false;
            }
            string? sValue = reader.GetAttribute("Value");
            if (sValue == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameStatistics(): sValue=null");
               return false;
            }
            int value = Int32.Parse(sValue);
            GameStatistic stat = new GameStatistic(key, value);
            statistics.Add(stat);
         }
         if (0 < count)
            reader.Read(); // get past </GameStatistics>
         return true;
      }
      private bool ReadXmlGameCommands(XmlReader reader, IGameCommands gameCmds)
      {
         gameCmds.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): reader.IsStartElement(GameCommands) = false");
            return false;
         }
         if (reader.Name != "GameCommands")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): GameCommands != (node=" + reader.Name + ")");
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): Count=null");
            return false;
         }
         //-------------------------------------
         int count = int.Parse(sCount);
         for (int i = 0; i < count; ++i)
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): reader.IsStartElement(GameCommand) = false");
               return false;
            }
            if (reader.Name != "GameCommand")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): GameCommand != (node=" + reader.Name + ")");
               return false;
            }
            string? sAction = reader.GetAttribute("Action");
            if (sAction == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): sAction=null");
               return false;
            }
            GameAction action = StringToGameAction(sAction);
            if (GameAction.Error == action)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): String_ToGameAction() returned false");
               return false;
            }
            //------------------------------------
            string? sActionDieRoll = reader.GetAttribute("ActionDieRoll");
            if (sActionDieRoll == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): sActionDieRoll=null");
               return false;
            }
            GameAction dieRollAction = StringToGameAction(sActionDieRoll);
            if (GameAction.Error == dieRollAction)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): String_ToGameAction() returned false");
               return false;
            }
            //------------------------------------
            string? sEventActive = reader.GetAttribute("EventActive");
            if (sEventActive == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): sEventActive=null");
               return false;
            }
            //------------------------------------
            string? sGamePhase = reader.GetAttribute("Phase");
            if (null == sGamePhase)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): sGamePhase=null");
               return false;
            }
            GamePhase phase = GamePhase.Error;
            switch (sGamePhase)
            {
               case "GameSetup": phase = GamePhase.GameSetup; break;
               case "RandomMovement": phase = GamePhase.RandomMovement; break;
               case "AlienMovement": phase = GamePhase.AlienMovement; break;
               case "TownspersonMovement": phase = GamePhase.TownspersonMovement; break;
               case "Conversations": phase = GamePhase.Conversations; break;
               case "Influences": phase = GamePhase.Influences; break;
               case "Combats": phase = GamePhase.Combats; break;
               case "Iterrogations": phase = GamePhase.Iterrogations; break;
               case "ImplantRemovals": phase = GamePhase.ImplantRemovals; break;
               case "AlienTakeovers": phase = GamePhase.AlienTakeovers; break;
               case "GameEnd": phase = GamePhase.GameEnd; break;
               default:
                  Logger.Log(LogEnum.LE_ERROR, "Read_XmlGameCommands(): reached default with sGamePhase=" + sGamePhase);
                  return false;
            }
            //------------------------------------
            IGameCommand gameCmd = new GameCommand(phase, dieRollAction, sEventActive, action);
            gameCmds.Add(gameCmd);
         }
         if (0 < count)
            reader.Read(); // get past </GameCommands>
         return true;
      }
      private bool ReadXmlAlienPlayer(XmlReader reader, ref IPlayerAlien? player)
      {
         player = null;
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reader.IsStartElement(PlayerAlien) = false");
            return false;
         }
         if (reader.Name != "PlayerAlien")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): PlayerAlien != (node=" + reader.Name + ")");
            return false;
         }
         string? sValue = reader.GetAttribute("value");
         if (null == sValue)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): sValue=null");
            return false;
         }
         //-------------------------------------
         if( "Computer" == sValue )
         {
            PlayerAlienComputer computer = new PlayerAlienComputer();
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reader.IsStartElement(StrategyPrimary) = false");
               return false;
            }
            if (reader.Name != "StrategyPrimary")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): StrategyPrimary != (node=" + reader.Name + ")");
               return false;
            }
            string? sStrategyPrimary = reader.GetAttribute("value");
            if (sStrategyPrimary == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): sStrategyPrimary=null");
               return false;
            }
            switch(sStrategyPrimary)
            {
               case "DEFEND_ZEBULON": computer.myBehavior.StrategyPrimary = AlienStrategyEnum.DEFEND_ZEBULON; break;
               case "SURROUND_ZEBULON": computer.myBehavior.StrategyPrimary = AlienStrategyEnum.SURROUND_ZEBULON; break;
               case "FIENT_ZEBULON": computer.myBehavior.StrategyPrimary = AlienStrategyEnum.FIENT_ZEBULON; break;
               case "KEEP_HIDDEN": computer.myBehavior.StrategyPrimary = AlienStrategyEnum.KEEP_HIDDEN; break;
               case "ATTACK_TOWNSPEOPLE": computer.myBehavior.StrategyPrimary = AlienStrategyEnum.ATTACK_TOWNSPEOPLE; break;
               case "MAX_TAKEOVER": computer.myBehavior.StrategyPrimary = AlienStrategyEnum.MAX_TAKEOVER; break;
               default:
                  Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reached default sStrategyPrimary=" + sStrategyPrimary);
                  return false;
            }
            //-----------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reader.IsStartElement(StrategySecondary) = false");
               return false;
            }
            if (reader.Name != "StrategySecondary")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): StrategySecondary != (node=" + reader.Name + ")");
               return false;
            }
            string? sStrategySecondary = reader.GetAttribute("value");
            if (sStrategySecondary == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): sStrategySecondary=null");
               return false;
            }
            switch (sStrategySecondary)
            {
               case "DEFEND_ZEBULON": computer.myBehavior.StrategySecondary = AlienStrategyEnum.DEFEND_ZEBULON; break;
               case "SURROUND_ZEBULON": computer.myBehavior.StrategySecondary = AlienStrategyEnum.SURROUND_ZEBULON; break;
               case "FIENT_ZEBULON": computer.myBehavior.StrategySecondary = AlienStrategyEnum.FIENT_ZEBULON; break;
               case "KEEP_HIDDEN": computer.myBehavior.StrategySecondary = AlienStrategyEnum.KEEP_HIDDEN; break;
               case "ATTACK_TOWNSPEOPLE": computer.myBehavior.StrategySecondary = AlienStrategyEnum.ATTACK_TOWNSPEOPLE; break;
               case "MAX_TAKEOVER": computer.myBehavior.StrategySecondary = AlienStrategyEnum.MAX_TAKEOVER; break;
               default:
                  Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reached default sStrategySecondary=" + sStrategySecondary);
                  return false;
            }
            //-----------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reader.IsStartElement(Risky) = false");
               return false;
            }
            if (reader.Name != "Risky")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): Risky != (node=" + reader.Name + ")");
               return false;
            }
            string? sRisky = reader.GetAttribute("value");
            if (sRisky == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): sRisky=null");
               return false;
            }
            computer.myBehavior.Risky = Int32.Parse(sRisky);
            //-----------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reader.IsStartElement(Stealthy) = false");
               return false;
            }
            if (reader.Name != "Stealthy")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): Stealthy != (node=" + reader.Name + ")");
               return false;
            }
            string? sStealthy = reader.GetAttribute("value");
            if (sStealthy == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): sStealthy=null");
               return false;
            }
            computer.myBehavior.Stealthy = Int32.Parse(sStealthy);
            //-----------------------------
            player = computer;
            reader.Read(); // get past </PlayerAlien>
         }
         else
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reached default value=" + sValue);
            return false;
         }
         return true;
      }
      private bool ReadXmlTownPlayer(XmlReader reader, IPlayerTown player)
      {
         return true;
      }
      private bool ReadXmlRandomMoves(XmlReader reader, List<RandomMoveData> moves)
      {
         moves.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlRandomMoves(): reader.IsStartElement(RandomMoves) = false");
            return false;
         }
         if (reader.Name != "RandomMoves")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlRandomMoves(): RandomMoves != (node=" + reader.Name + ")");
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlRandomMoves(): Count=null");
            return false;
         }
         //-------------------------------------
         int count = int.Parse(sCount);
         for (int i = 0; i < count; ++i)
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlRandomMoves(): IsStartElement(RandomMove) returned false");
               return false;
            }
            if (reader.Name != "RandomMove")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlRandomMoves(): RandomMove != " + reader.Name);
               return false;
            }
            string? name = reader.GetAttribute("Name");
            if (name == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlRandomMoves(): name=null");
               return false;
            }
            string? buildingName = reader.GetAttribute("BuildingName");
            if (buildingName == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlRandomMoves(): buildingName=null");
               return false;
            }
            string? sBrushIndex = reader.GetAttribute("BrushIndex");
            if (sBrushIndex == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlRandomMoves(): BrushIndex=null");
               return false;
            }
            int brushIndex = Int32.Parse(sBrushIndex);
            RandomMoveData move = new RandomMoveData(name, buildingName, brushIndex);
            moves.Add(move);
         }
         if (0 < count)
            reader.Read(); // get past </RandomMoves>
         return true;
      }
      private bool ReadXmlAlienTakeovers(XmlReader reader, IMapItemTakeovers takeovers)
      {
         takeovers.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): reader.IsStartElement(Takeovers) = false");
            return false;
         }
         if (reader.Name != "Takeovers")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Takeovers != (node=" + reader.Name + ")");
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Count=null");
            return false;
         }
         //-------------------------------------
         int count = int.Parse(sCount);
         for (int i = 0; i < count; ++i)
         {
            IMapItemTakeover takeover = new MapItemTakeover();
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): IsStartElement(Takeover) returned false");
               return false;
            }
            if (reader.Name != "Takeover")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Takeover != " + reader.Name);
               return false;
            }
            //-------------------------------------
            IMapItem? alien = null;
            if (false == ReadXmlMapItem(reader, ref alien))
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Read_XmlMapItem(alien) returned false");
               return false;
            }
            if (null == alien)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Read_XmlMapItem(alien) returned null");
               return false;
            }
            takeover.Alien = alien;
            //-------------------------------------
            IMapItem? victim = null;
            if (false == ReadXmlMapItem(reader, ref victim))
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Read_XmlMapItem(victim) returned false");
               return false;
            }
            if (null == victim)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Read_XmlMapItem(victim) returned null");
               return false;
            }
            takeover.Victim = victim;
            //-------------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): IsStartElement(Observers) returned false");
               return false;
            }
            if (reader.Name != "Observers")
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Observers != " + reader.Name);
               return false;
            }
            //-------------------------------------
            string? sCount1 = reader.GetAttribute("count");
            if (null == sCount1)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Count1=null");
               return false;
            }
            int count1 = Int32.Parse(sCount1);
            for (int i1 = 0; i1 < count1; ++i1)
            {
               //------------------------------------
               reader.Read();
               if (false == reader.IsStartElement())
               {
                  Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): reader.IsStartElement(Observer) = false");
                  return false;
               }
               if (reader.Name != "Observer")
               {
                  Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): Observer != (node=" + reader.Name + ")");
                  return false;
               }
               string? sObsereverName = reader.GetAttribute("name");
               if (sObsereverName == null)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): sObsereverName=null");
                  return false;
               }
               IMapItem? observer = theMapItems.Find(sObsereverName);
               if( null == observer )
               {
                  Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienTakeovers(): observer=null");
                  return false;
               }
               takeover.Observers.Add(observer);
            }
            if (0 < count1)
               reader.Read(); // get past </Observers>
            reader.Read(); // get past </Takeover>
            takeovers.Add(takeover);
         }
         if (0 < count)
            reader.Read(); // get past </Takeovers>
         return true;
      }
      private bool ReadXmlMapItemMoves(XmlReader reader, IMapItemMoves mapItemMoves)
      {
         mapItemMoves.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): IsStartElement(MapItemMoves) returned false");
            return false;
         }
         if (reader.Name != "MapItemMoves")
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): MapItemMoves != (node=" + reader.Name + ")");
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): count=null");
            return false;
         }
         int count = int.Parse(sCount);
         for (int i = 0; i < count; ++i)
         {
            IMapItemMove mim = new MapItemMove();
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): IsStartElement(MapItemMove) returned false");
               return false;
            }
            if (reader.Name != "MapItemMove")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): MapItemMove != (node=" + reader.Name + ")");
               return false;
            }
            string? miName = reader.GetAttribute("value");
            if (null == miName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): miName=null");
               return false;
            }
            //----------------------------------------------
            IMapItem? mi = null;
            if (false == ReadXmlMapItem(reader, ref mi))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): ReadXmlMapItem() returned false");
               return false;
            }
            if (null == mi)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): mi=null");
               return false;
            }
            mim.MapItem = mi;
            //----------------------------------------------
            ITerritory? oldT = null;
            if( false == ReadXmlTerritory(reader,ref oldT))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): ReadXmlTerritory(oldT) returned false");
               return false;
            }
            mim.OldTerritory = oldT;
            //----------------------------------------------
            ITerritory? newT = null;
            if (false == ReadXmlTerritory(reader, ref newT))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): ReadXmlTerritory(newT) returned false");
               return false;
            }
            mim.NewTerritory = newT;
            //----------------------------------------------
            IMapPath? path = null;
            if (false == ReadXmlMapItemMoveBestPath(reader, ref path))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): ReadXmlMapItemMoveBestPath() returned false");
               return false;
            }
            if (null == path)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoves(): ReadXmlMapItemMoveBestPath() returned path=null");
               return false;
            }
            reader.Read(); // get past </MapItemMove>
            mim.BestPath = path;
            //----------------------------------------------
            mapItemMoves.Add(mim);
         }
         if (0 < count)
            reader.Read(); // get past </MapItemMoves>
         return true;
      }
      private bool ReadXmlMapItemMoveBestPath(XmlReader reader, ref IMapPath? path)
      {
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): IsStartElement(BestPath) returned false");
            return false;
         }
         if (reader.Name != "BestPath")
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): BestPath != (node=" + reader.Name + ")");
            return false;
         }
         string? sName = reader.GetAttribute("name");
         if (null == sName)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): sName=null");
            return false;
         }
         //------------------------------
         string? sMetric = reader.GetAttribute("metric");
         if (null == sMetric)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): sMetric=null");
            return false;
         }
         double metric = Convert.ToDouble(sMetric);
         //------------------------------
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): sCount=null");
            return false;
         }
         int count = int.Parse(sCount);
         //------------------------------
         List<ITerritory> territories = new List<ITerritory>();
         for (int i = 0; i < count; ++i)
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): IsStartElement(Territory) returned false");
               return false;
            }
            if (reader.Name != "Territory")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): MapItemMoves != (node=" + reader.Name + ")");
               return false;
            }
            string? tName = reader.GetAttribute("name");
            if (null == tName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): tName=null");
               return false;
            }
            ITerritory? t = Territories.theTerritories.Find(tName);
            if (null == t)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlMapItemMoveBestPath(): tName=null for tName=" + tName);
               return false;
            }
            territories.Add(t);
         }
         if (0 < count)
            reader.Read(); // get past </BestPath>
         path = new MapPath(sName);
         path.Metric = metric;
         path.Territories = territories;
         return true;
      }
      private bool ReadXmlMapItems(XmlReader reader, IMapItems mapItems, string attribute)
      {
         mapItems.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_MapItems(): IsStartElement(MapItems)=null");
            return false;
         }
         if (reader.Name != "MapItems")
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_MapItems(): MapItems != (node=" + reader.Name + ")");
            return false;
         }
         string? sAttribute = reader.GetAttribute("value");
         if (sAttribute != attribute)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_MapItems(): (sAttribute=" + sAttribute + ") != (attribute=" + attribute + ")");
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_MapItems(): Count=null");
            return false;
         }
         int count = int.Parse(sCount);
         for (int i = 0; i < count; ++i)
         {
            IMapItem? mapItem = null;
            if (false == ReadXmlMapItem(reader, ref mapItem))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_MapItems(): ReadXml_MapItem() returned false");
               return false;
            }
            if (null == mapItem)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_MapItems(): mapItem=null");
               return false;
            }
            mapItems.Add(mapItem);
         }
         if (0 < count)
            reader.Read(); // get past </MapItems>
         return true;
      }
      private bool ReadXmlMapItem(XmlReader reader, ref IMapItem? mi)
      {
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItem(): reader.IsStartElement(Name) = false");
            return false;
         }
         if (reader.Name != "MapItem")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItem(): Name != (node=" + reader.Name + ")");
            return false;
         }
         string? sName = reader.GetAttribute("name");
         if (null == sName)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItem(): sName=null");
            return false;
         }
         if ("null" == sName)
         {
            mi = null;
         }
         else
         {
            mi = theMapItems.Find(sName);
            if (null == mi)
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItem(): unable to find mapitem=" + sName);
               return false;
            }
         }
         return true;
      }
      private bool ReadXmlStacks(XmlReader reader, IStacks stacks, string attribute)
      {
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_Stacks(): IsStartElement(Stacks) returned false");
            return false;
         }
         if (reader.Name != "Stacks")
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_Stacks(): Stacks != (node=" + reader.Name + ")");
            return false;
         }
         string? sName = reader.GetAttribute("value");
         if (null == sName)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_Stacks(): sName=null for attribute=" + attribute);
            return false;
         }
         if (attribute != sName)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_Stacks(): sName=" + sName + " not equal to attribute=" + attribute);
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXml_Stacks(): count=null");
            return false;
         }
         int count = int.Parse(sCount);
         //---------------------------------------------
         for (int i = 0; i < count; ++i)
         {
            IStack? stack = null;
            if( false == ReadXmlStack(reader, ref stack))
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_Stacks(): ReadXml_Stack() returned false");
               return false;
            }
            if( null == stack )
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXml_Stacks(): ReadXml_Stack() returned null");
               return false;
            }
            stacks.Add(stack);
         }
         if (0 < count)
            reader.Read(); // get past </Stacks>
         return true;
      }
      private bool ReadXmlStack(XmlReader reader, ref IStack? stack)
      {
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlStacks(): IsStartElement(Stack) returned false");
            return false;
         }
         if (reader.Name != "Stack")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlStacks(): Stack != (node=" + reader.Name + ")");
            return false;
         }
         string? tName = reader.GetAttribute("value");
         if (null == tName)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlStacks(): tName=null");
            return false;
         }
         if( "Null"  == tName )
         {
            stack = null;
            return true;
         }
         ITerritory? t = Territories.theTerritories.Find(tName);
         if (null == t)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlStacks(): t=null for tName=" + tName);
            return false;
         }
         //---------------------------------------------
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlStacks(): IsStartElement(IsStacked) returned false");
            return false;
         }
         if (reader.Name != "IsStacked")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlStacks(): IsStacked != (node=" + reader.Name + ")");
            return false;
         }
         string? sIsStacked = reader.GetAttribute("value");
         if (null == sIsStacked)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlStacks(): sIsStacked=null");
            return false;
         }
         bool isStacked = Convert.ToBoolean(sIsStacked);
         //---------------------------------------------
         IMapItems mapItems = new MapItems();
         if (false == ReadXmlMapItems(reader, mapItems, tName))
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlStacks(): ReadXml_MapItems() returned false for tName=" + tName);
            return false;
         }
         stack = new Stack(t);
         stack.IsStacked = isStacked;
         stack.MapItems = mapItems;
         reader.Read(); // get past </Stack>
         return true;
      }
      private bool ReadXmlTerritories(XmlReader reader, ITerritories territories, string listName)
      {
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritories(): IsStartElement(listName) returned false");
            return false;
         }
         if (reader.Name != listName)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritories(): " + listName + " != (node=" + reader.Name + ")");
            return false;
         }
         string? tCount = reader.GetAttribute("count");
         if (null == tCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritories(): tCount=null");
            return false;
         }
         int count = Int32.Parse(tCount);
         for(int i=0; i< count; i++)
         {
            ITerritory? t = null;
            if( false == ReadXmlTerritory( reader, ref t))
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritories(): Read_XmlTerritory() returned false");
               return false;
            }
            if( null == t )
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritories(): t=null");
               return false;
            }
            territories.Add(t);
         }
         if( 0 < count )
            reader.Read();
         return true;
      }
      private bool ReadXmlTerritory(XmlReader reader, ref ITerritory? t)
      {
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritory(): IsStartElement(Territory)=false");
            return false;
         }
         if (reader.Name != "Territory")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritory(): Territory != (node=" + reader.Name + ")");
            return false;
         }
         string? tName = reader.GetAttribute("value");
         if (null == tName)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritory(): GetAttribute() returned false");
            return false;
         }
         if ("Null" == tName)
         {
            t = null;
         }
         else if ("Offboard_" == tName)
         {
            t = new Territory();
         }
         else
         {
            t = Territories.theTerritories.Find(tName);
            if( null == t )
            {
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlTerritory(): Territories.theTerritories.Find() returned null for tName=" + tName);
               return false;
            }
         }
         return true;
      }
      private bool ReadXmlMapItemCombat(XmlReader reader, IMapItemCombat combat)
      {
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): reader.IsStartElement(MapItemCombat) = false");
            return false;
         }
         if (reader.Name != "MapItemCombat")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlAlienPlayer(): MapItemCombat != (node=" + reader.Name + ")");
            return false;
         }
         //----------------------------------------------
         if (false == ReadXmlMapItems(reader, combat.Attackers, "Attackers"))
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): ReadXml_MapItems() returned false for Attackers");
            return false;
         }
         //----------------------------------------------
         if (false == ReadXmlMapItems(reader, combat.Defenders, "Defenders"))
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): ReadXml_MapItems() returned false for Defenders");
            return false;
         }
         //----------------------------------------------
         ITerritory? t2 = null;
         if (false == ReadXmlTerritory(reader, ref t2))
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): Read_XmlTerritory(Territory) returned false");
            return false;
         }
         if( null == t2 )
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): Read_XmlTerritory(Territory) returned null for t2");
            return false;
         }
         combat.Territory = t2;
         //----------------------------------------------
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): IsStartElement(Result) returned false");
            return false;
         }
         if (reader.Name != "Result")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): GResultid != (node=" + reader.Name + ")");
            return false;
         }
         string? sResult = reader.GetAttribute("value");
         if (null == sResult)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): sResult=null");
            return false;
         }
         switch (sResult)
         {
            case "DefenderWins": combat.Result = CombatResult.DefenderWins; break;
            case "AttackerWins": combat.Result = CombatResult.AttackerWins; break;
            case "DefenderFlees": combat.Result = CombatResult.DefenderFlees; break;
            case "AttackerFlees": combat.Result = CombatResult.AttackerFlees; break;
            case "Uninitialized": combat.Result = CombatResult.Uninitialized; break; 
            default:
               Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): reached default with sResult=" + sResult);
               return false;
         }
         //----------------------------------------------
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): IsStartElement(DieRoll) returned false");
            return false;
         }
         if (reader.Name != "DieRoll")
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): DieRoll != (node=" + reader.Name + ")");
            return false;
         }
         string? sDieRoll = reader.GetAttribute("value");
         if (null == sDieRoll)
         {
            Logger.Log(LogEnum.LE_ERROR, "Read_XmlMapItemCombat(): sDieRoll=null");
            return false;
         }
         combat.DieRoll = Int32.Parse(sDieRoll);
         reader.Read(); // get past </MapItemCombat>
         return true;
      }
      private bool ReadXmlEnteredHexes(XmlReader reader, List<EnteredHex> hexes)
      {
         hexes.Clear();
         reader.Read();
         if (false == reader.IsStartElement())
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): IsStartElement(EnteredHexes) returned false");
            return false;
         }
         if (reader.Name != "EnteredHexes")
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): EnteredHexes != (node=" + reader.Name + ")");
            return false;
         }
         string? sCount = reader.GetAttribute("count");
         if (null == sCount)
         {
            Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): count=null");
            return false;
         }
         int count = int.Parse(sCount);
         for (int i = 0; i < count; ++i)
         {
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): IsStartElement(EnteredHex) returned false");
               return false;
            }
            if (reader.Name != "EnteredHex")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): EnteredHexes != (node=" + reader.Name + ")");
               return false;
            }
            string? sId = reader.GetAttribute("value");
            if (null == sId)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): sId=null");
               return false;
            }
            //-----------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): IsStartElement(Day) returned false");
               return false;
            }
            if (reader.Name != "Day")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): Day != (node=" + reader.Name + ")");
               return false;
            }
            string? sDay = reader.GetAttribute("value");
            if (null == sDay)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): sDay=null");
               return false;
            }
            int day = Convert.ToInt32(sDay);
            //-----------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): IsStartElement(Date) returned false");
               return false;
            }
            if (reader.Name != "Date")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): Date != (node=" + reader.Name + ")");
               return false;
            }
            string? date = reader.GetAttribute("value");
            if (null == date)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): Date=null");
               return false;
            }
            //-----------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): IsStartElement(Time) returned false");
               return false;
            }
            if (reader.Name != "Time")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): Time != (node=" + reader.Name + ")");
               return false;
            }
            string? time = reader.GetAttribute("value");
            if (null == time)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): time=null");
               return false;
            }
            //-----------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): IsStartElement(TerritoryName) returned false");
               return false;
            }
            if (reader.Name != "TerritoryName")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): TerritoryName != (node=" + reader.Name + ")");
               return false;
            }
            string? territoryName = reader.GetAttribute("value");
            if (null == territoryName)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): territoryName=null");
               return false;
            }
            //-----------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): IsStartElement(MapPoint) returned false");
               return false;
            }
            if (reader.Name != "MapPoint")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): MapPoint != (node=" + reader.Name + ")");
               return false;
            }
            string? sX = reader.GetAttribute("X");
            if (null == sX)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): sX=null");
               return false;
            }
            double x = Convert.ToDouble(sX);
            string? sY = reader.GetAttribute("Y");
            if (null == sY)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): sY=null");
               return false;
            }
            double y = Convert.ToDouble(sY);
            IMapPoint mp = new MapPoint(x, y);
            //-----------------------------------
            reader.Read();
            if (false == reader.IsStartElement())
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): IsStartElement(ColorAction) returned false");
               return false;
            }
            if (reader.Name != "ColorAction")
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): ColorAction != (node=" + reader.Name + ")");
               return false;
            }
            string? sColorAction = reader.GetAttribute("value");
            if (null == sColorAction)
            {
               Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): sColorAction=null");
               return false;
            }
            ColorActionEnum colorAction = ColorActionEnum.CAE_START;
            switch (sColorAction)
            {
               case "CAE_START": colorAction = ColorActionEnum.CAE_START; break;
               case "CAE_ENTER": colorAction = ColorActionEnum.CAE_ENTER; break;
               case "CAE_RETREAT": colorAction = ColorActionEnum.CAE_RETREAT; break;
               case "CAE_STOP": colorAction = ColorActionEnum.CAE_STOP; break;
               default: Logger.Log(LogEnum.LE_ERROR, "ReadXmlEnteredHexes(): reached default sColorAction=" + sColorAction); return false;
            }
            reader.Read(); // get past </EnteredHex>
            EnteredHex hex = new EnteredHex(mp);
            hex.Identifer = sId;
            hex.Date = date;
            hex.Time = time;
            hex.TerritoryName = territoryName;
            hex.ColorAction = colorAction;
            hexes.Add(hex);
         }
         if (0 < count)
            reader.Read(); // get past </EnteredHexes>
         return true;
      }
      //--------------------------------------------------
      private XmlDocument? CreateXmlGameInstance(IGameInstance gi)
      {
         XmlDocument aXmlDocument = new XmlDocument();
         aXmlDocument.LoadXml("<GameInstance></GameInstance>");
         if (null == aXmlDocument.DocumentElement)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement=null");
            return null;
         }
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): root is null");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlListingOfMapItems(aXmlDocument, gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): CreateXml_ListingOfMapItems() returned false");
            return null;
         }
         //------------------------------------------
         XmlElement? versionElem = aXmlDocument.CreateElement("Version");
         if (null == versionElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null");
            return null;
         }
         int majorVersion = GetMajorVersion();
         if (majorVersion < 0)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance():  0 > majorVersion=" + majorVersion.ToString());
            return null;
         }
         versionElem.SetAttribute("value", majorVersion.ToString());
         XmlNode? versionNode = root.AppendChild(versionElem);
         if (null == versionNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(versionNode) returned null");
            return null;
         }
         //------------------------------------------
         XmlElement? elem = aXmlDocument.CreateElement("Guid");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for Guid");
            return null;
         }
         elem.SetAttribute("value", gi.GameGuid.ToString());
         XmlNode? node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(Guid) returned null");
            return null;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("EventActive");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for EventActive");
            return null;
         }
         elem.SetAttribute("value", gi.EventActive);
         node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(EventActive) returned null");
            return null;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("EventDisplayed");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for EventDisplayed");
            return null;
         }
         elem.SetAttribute("value", gi.EventDisplayed);
         node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(EventDisplayed) returned null");
            return null;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("GameTurn");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for GameTurn");
            return null;
         }
         elem.SetAttribute("value", gi.GameTurn.ToString());
         node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(GameTurn) returned null");
            return null;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("GamePhase");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for GamePhase");
            return null;
         }
         elem.SetAttribute("value", gi.GamePhase.ToString());
         node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(GamePhase) returned null");
            return null;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("EndGameReason");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for EndGameReason");
            return null;
         }
         elem.SetAttribute("value", gi.EndGameReason);
         node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(EndGameReason) returned null");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlGameOptions(aXmlDocument, gi.Options))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlGameOptions() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlGameStatistics(aXmlDocument, gi.Statistics))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlGameStatistics() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlGameCommands(aXmlDocument, gi.GameCommands))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlGameCommands() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlTownPlayer(aXmlDocument, gi.PlayerTown))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): CreateXmlTownPlayer() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlAlienPlayer(aXmlDocument, gi.PlayerAlien))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): CreateXmlAlienPlayer() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlRandomMoves(aXmlDocument, gi.RandomMoves))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlRandomMoves() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlAlienTakeovers(aXmlDocument, gi.Takeovers))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlAlienTakeovers() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlMapItemMoves(aXmlDocument, gi.MapItemMoves))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): CreateXml_MapItemMoves(MapItemMoves) returned false");
            return null;
         }
         //------------------------------------------
         Logger.Log(LogEnum.LE_GAME_INIT, "CreateXml_GameInstance(): Create_XmlStacks() stacks=" + gi.Stacks.ToString());
         if (false == CreateXmlStacks(aXmlDocument, gi.Stacks, "Stacks"))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): CreateXml_Stacks(Stacks) returned false");
            return null;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("SelectedStack");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for SelectedStack");
            return null;
         }
         if( null == gi.SelectedStack )
            elem.SetAttribute("value", "Null");
         else
            elem.SetAttribute("value", gi.SelectedStack.Territory.ToString());
         node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(NumTownGuessesForZebulonLocation) returned null");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlTerritories(aXmlDocument, gi.ZebulonTerritories, "ZebulonTerritories"))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlTerritories(ZebulonTerritories) returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlTerritories(aXmlDocument, gi.SelectedTerritories, "SelectedTerritories"))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlTerritories(SelectedTerritories) returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlTerritory(aXmlDocument, root, gi.SelectedTerritory))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlTerritory() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlMapItems(aXmlDocument, root, gi.SelectedMapItems, "SelectedMapItems"))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlMapItems() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlMapItems(aXmlDocument, root, gi.DeadPeople, "DeadPeople"))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlMapItems() returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlMapItem(aXmlDocument, root, gi.Zebulon))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlMapItem(Zebulon) returned false");
            return null;
         }
         //------------------------------------------
         if (false == CreateXmlMapItemCombat(aXmlDocument, gi.MapItemCombat))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): Create_XmlMapItemCombat() returned false");
            return null;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("NumTownGuessesForZebulonLocation");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for NumTownGuessesForZebulonLocation");
            return null;
         }
         elem.SetAttribute("value", gi.NumTownGuessesForZebulonLocation.ToString());
         node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(NumTownGuessesForZebulonLocation) returned null");
            return null;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("IsAlienAckedRandomMovement");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): aXmlDocument.DocumentElement.LastChild=null for IsAlienAckedRandomMovement");
            return null;
         }
         elem.SetAttribute("value", gi.IsAlienAckedRandomMovement.ToString());
         node = root.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_GameInstance(): AppendChild(IsAlienAckedRandomMovement) returned null");
            return null;
         }
         return aXmlDocument;
      }
      private bool CreateXmlListingOfMapItems(XmlDocument aXmlDocument, IGameInstance gi)
      {
         theMapItems.Clear();
         //-----------------------------------
         theMapItems.Add(gi.Zebulon);
         //-----------------------------------
         foreach (IMapItem mi in gi.DeadPeople)
            theMapItems.Add(mi);
         foreach (IMapItemMove mim in gi.MapItemMoves)
         {
            if (null == theMapItems.Find(mim.MapItem.Name))
               theMapItems.Add(mim.MapItem);
         }
         foreach (IStack stack in gi.Stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if (null == theMapItems.Find(mi.Name))
                  theMapItems.Add(mi);
            }
         }
         //======================================================
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): root is null");
            return false;
         }
         XmlElement? mapItemsElem = aXmlDocument.CreateElement("MapItems");
         if (null == mapItemsElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(MapItemsElem) returned null");
            return false;
         }
         mapItemsElem.SetAttribute("count", theMapItems.Count.ToString());
         XmlNode? mapItemsNode = root.AppendChild(mapItemsElem);
         if (null == mapItemsNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(MapItemsNode) returned null");
            return false;
         }
         //--------------------------------
         int i = 0;
         foreach (IMapItem mi in theMapItems)
         {
            XmlElement? miElem = aXmlDocument.CreateElement("MapItem");
            if (null == miElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(miElem) returned null");
               return false;
            }
            mapItemsElem.SetAttribute("index", i.ToString());
            i++;
            XmlNode? miNode = mapItemsNode.AppendChild(miElem);
            if (null == miNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(miNode) returned null");
               return false;
            }
            //--------------------------------
            if (null == mi)
            {
               miElem.SetAttribute("value", "null"); // MapItem
               return true;
            }
            else
            {
               miElem.SetAttribute("value", mi.Name);
            }
            //--------------------------------
            XmlElement? elem = aXmlDocument.CreateElement("TopImageName");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(TopImageName) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.TopImageName);
            XmlNode? node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(TopImageName) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("BottomImageName");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(BottomImageName) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.BottomImageName);
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(BottomImageName) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("OverlayImageName");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(OverlayImageName) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.OverlayImageName);
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXmlGameInstance(): AppendChild(OverlayImageName) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("Zoom");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(Zoom) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.Zoom.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(Zoom) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsMoved");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsMoved) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsMoved.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsMoved) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsKilled");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsKilled) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsKilled.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsKilled) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("LocationX");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(LocationX) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.Location.X.ToString("F3"));
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(LocationX) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("LocationY");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(LocationY) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.Location.Y.ToString("F3"));
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(LocationY) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("TerritoryCurrent");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(TerritoryCurrent) returned null");
               return false;
            }
            if ("OffBoard" == mi.TerritoryCurrent.Name)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): Invalid State mi.Name=" + mi.Name + " is Offbaord!");
               return false;
            }
            elem.SetAttribute("value", mi.TerritoryCurrent.Name);
            elem.SetAttribute("type", mi.TerritoryCurrent.Subname);
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(TerritoryCurrent) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("TerritoryStarting");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(TerritoryStarting) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.TerritoryStarting.Name);
            elem.SetAttribute("type", mi.TerritoryStarting.Subname);
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(TerritoryStarting) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("Combat");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(Combat) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.Combat.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(Combat) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("Influence");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(Influence) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.Influence.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(Influence) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("Movement");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(Movement) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.Movement.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(Movement) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("MovementOriginal");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(MovementOriginal) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.MovementOriginal.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(MovementOriginal) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("MovementUsed");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(MovementUsed) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.MovementUsed.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(MovementUsed) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsKnockedout");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsKnockedout) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsKnockedout.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsKnockedout) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsKnockedoutThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsKnockedoutThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsKnockedoutThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsKnockedoutThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsAlienUnknown");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsAlienUnknown) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsAlienUnknown.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsAlienUnknown) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsAlienKnown");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsAlienKnown) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsAlienKnown.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsAlienKnown) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsControlled");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsControlled) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsControlled.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsControlled) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsImplantHeld");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsImplantHeld) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsImplantHeld.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsImplantHeld) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsImplantRemovalAttempt");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsImplantRemovalAttempt) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsImplantRemovalAttempt.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsImplantRemovalAttempt) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsInterrogated");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsInterrogated) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsInterrogated.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsInterrogated) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsSkeptical");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsSkeptical) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsSkeptical.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsSkeptical) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsStunned");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsStunned) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsStunned.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsStunned) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsStunnedThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsStunnedThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsStunnedThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsStunnedThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsSurrendered");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsSurrendered) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsSurrendered.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsSurrendered) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsTiedUp");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsTiedUp) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsTiedUp.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsTiedUp) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsWary");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsWary) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsWary.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsWary) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsMovingThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsMovingThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsMovingThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsMovingThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsConversedThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsConversedThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsConversedThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsConversedThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsInfluencedThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsInfluencedThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsInfluencedThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsInfluencedThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsCombatThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsCombatThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsCombatThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsCombatThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsImplantRemovalAttemptThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsImplantRemovalAttemptThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsImplantRemovalAttemptThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsImplantRemovalAttemptThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsObserveThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsObserveThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsObserveThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsObserveThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsObservedThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsObservedThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsObservedThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsObservedThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsTakenOverThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsTakenOverThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsTakenOverThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsTakenOverThisTurn) returned null");
               return false;
            }
            //--------------------------------
            elem = aXmlDocument.CreateElement("IsSkepticalWhenTurningWaryThisTurn");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): CreateElement(IsSkepticalWhenTurningWaryThisTurn) returned null");
               return false;
            }
            elem.SetAttribute("value", mi.IsSkepticalWhenTurningWaryThisTurn.ToString());
            node = miNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlListingOfMapItems(): AppendChild(IsSkepticalWhenTurningWaryThisTurn) returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlGameOptions(XmlDocument aXmlDocument, Options options)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXmlGameOptions(): root is null");
            return false;
         }
         XmlElement? optionsElem = aXmlDocument.CreateElement("Options");
         if (null == optionsElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXmlGameOptions(): CreateElement(Options) returned null");
            return false;
         }
         optionsElem.SetAttribute("count", options.Count.ToString());
         XmlNode? optionsNode = root.AppendChild(optionsElem);
         if (null == optionsNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXmlGameOptions(): AppendChild(optionsNode) returned null");
            return false;
         }
         //--------------------------------
         foreach (Option option in options)
         {
            XmlElement? optionElem = aXmlDocument.CreateElement("Option");
            if (null == optionElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXmlGameOptions(): CreateElement(Option) returned null");
               return false;
            }
            optionElem.SetAttribute("Name", option.Name);
            optionElem.SetAttribute("IsEnabled", option.IsEnabled.ToString());
            XmlNode? optionNode = optionsNode.AppendChild(optionElem);
            if (null == optionNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXmlGameOptions(): AppendChild(optionNode) returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlGameStatistics(XmlDocument aXmlDocument, GameStatistics statistics)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameStatistics(): root is null");
            return false;
         }
         XmlElement? gameStatElem = aXmlDocument.CreateElement("GameStatistics");
         if (null == gameStatElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameStatistics(): CreateElement(gameStatElem) returned null");
            return false;
         }
         gameStatElem.SetAttribute("count", statistics.Count.ToString());
         XmlNode? statsNode = root.AppendChild(gameStatElem);
         if (null == statsNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameStatistics(): AppendChild(statsNode) returned null");
            return false;
         }
         //--------------------------------
         foreach (GameStatistic stat in statistics)
         {
            XmlElement? statElem = aXmlDocument.CreateElement("GameStatistic");
            if (null == statElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameStatistics(): CreateElement(GameStatistic) returned null");
               return false;
            }
            statElem.SetAttribute("Key", stat.Key);
            statElem.SetAttribute("Value", stat.Value.ToString());
            XmlNode? statNode = statsNode.AppendChild(statElem);
            if (null == statNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameStatistics(): AppendChild(statNode) returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlGameCommands(XmlDocument aXmlDocument, IGameCommands gameCommands)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameInstance(): root is null");
            return false;
         }
         XmlElement? gamecmdsElem = aXmlDocument.CreateElement("GameCommands");
         if (null == gamecmdsElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameInstance(): CreateElement(GameCommands) returned null");
            return false;
         }
         gamecmdsElem.SetAttribute("count", gameCommands.Count.ToString());
         XmlNode? gameCmdsNode = root.AppendChild(gamecmdsElem);
         if (null == gameCmdsNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameInstance(): AppendChild(gameCmdsNode) returned null");
            return false;
         }
         //--------------------------------
         for (int i = 0; i < gameCommands.Count; ++i)
         {
            IGameCommand? gameCmd = gameCommands[i];
            if (null == gameCmd)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameInstance(): gameCmd=null");
               return false;
            }
            XmlElement? gameCmdElem = aXmlDocument.CreateElement("GameCommand");
            if (null == gameCmdElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameInstance(): CreateElement(OptGameCommandion) returned null");
               return false;
            }
            //---------------------------------------
            gameCmdElem.SetAttribute("Action", gameCmd.Action.ToString());
            gameCmdElem.SetAttribute("ActionDieRoll", gameCmd.ActionDieRoll.ToString());
            gameCmdElem.SetAttribute("EventActive", gameCmd.EventActive.ToString());
            gameCmdElem.SetAttribute("Phase", gameCmd.Phase.ToString());
            XmlNode? gameCmdNode = gameCmdsNode.AppendChild(gameCmdElem);
            if (null == gameCmdNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlGameInstance(): AppendChild(gameCmdNode) returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlAlienPlayer(XmlDocument aXmlDocument, IPlayerAlien player)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): root is null");
            return false;
         }
         XmlElement? elem = aXmlDocument.CreateElement("PlayerAlien");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): aXmlDocument.DocumentElement.LastChild=null for PlayerAlien");
            return false;
         }
         XmlNode? parentNode = root.AppendChild(elem);
         if (null == parentNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): AppendChild(PlayerAlienComputer) returned null");
            return false;
         }
         //-----------------------------------------
         if (player is PlayerAlienComputer computer)
         {
            elem.SetAttribute("value", "Computer");
            elem = aXmlDocument.CreateElement("StrategyPrimary");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): aXmlDocument.DocumentElement.LastChild=null for StrategyPrimary");
               return false;
            }
            elem.SetAttribute("value", computer.myBehavior.StrategyPrimary.ToString());
            XmlNode? node = parentNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): AppendChild(StrategyPrimary) returned null");
               return false;
            }
            //-----------------------------------------
            elem = aXmlDocument.CreateElement("StrategySecondary");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): aXmlDocument.DocumentElement.LastChild=null for StrategySecondary");
               return false;
            }
            elem.SetAttribute("value", computer.myBehavior.StrategySecondary.ToString());
            node = parentNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): AppendChild(StrategySecondary) returned null");
               return false;
            }
            //-----------------------------------------
            elem = aXmlDocument.CreateElement("Risky");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): aXmlDocument.DocumentElement.LastChild=null for Risky");
               return false;
            }
            elem.SetAttribute("value", computer.myBehavior.Risky.ToString());
            node = parentNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): AppendChild(Risky) returned null");
               return false;
            }
            //-----------------------------------------
            elem = aXmlDocument.CreateElement("Stealthy");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): aXmlDocument.DocumentElement.LastChild=null for Stealthy");
               return false;
            }
            elem.SetAttribute("value", computer.myBehavior.Stealthy.ToString());
            node = parentNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienPlayer(): AppendChild(Stealthy) returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlTownPlayer(XmlDocument aXmlDocument, IPlayerTown player)
      {
         if (player is PlayerTownComputer computer)
         {

         }
         return true;
      }
      private bool CreateXmlRandomMoves(XmlDocument aXmlDocument, List<RandomMoveData> moves)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_RandomMoves(): root is null");
            return false;
         }
         XmlElement? randomMovesElem = aXmlDocument.CreateElement("RandomMoves");
         if (null == randomMovesElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_RandomMoves(): CreateElement(randomMovesElem) returned null");
            return false;
         }
         randomMovesElem.SetAttribute("count", moves.Count.ToString());
         XmlNode? movesNode = root.AppendChild(randomMovesElem);
         if (null == movesNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_RandomMoves(): AppendChild(movesNode) returned null");
            return false;
         }
         foreach(RandomMoveData data in moves)
         {
            XmlElement? elem = aXmlDocument.CreateElement("RandomMove");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_RandomMoves(): CreateElement(RandomMove) returned null");
               return false;
            }
            elem.SetAttribute("Name", data.myName);
            elem.SetAttribute("BuildingName", data.myBuildingName);
            elem.SetAttribute("BrushIndex", data.myBrushIndex.ToString());
            XmlNode? node = movesNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_RandomMoves(): AppendChild(movesNode) returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlAlienTakeovers(XmlDocument aXmlDocument, IMapItemTakeovers takeovers)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): root is null");
            return false;
         }
         XmlElement? alienTakeoversElem = aXmlDocument.CreateElement("Takeovers");
         if (null == alienTakeoversElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): CreateElement(alienTakeoversElem) returned null");
            return false;
         }
         alienTakeoversElem.SetAttribute("count", takeovers.Count.ToString());
         XmlNode? takeoversNode = root.AppendChild(alienTakeoversElem);
         if (null == takeoversNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): AppendChild(Takeovers) returned null");
            return false;
         }
         foreach (IMapItemTakeover takeover in takeovers)
         {
            XmlElement? takeoverElem = aXmlDocument.CreateElement("Takeover");
            if (null == takeoverElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): CreateElement(Takeover) returned null");
               return false;
            }
            XmlNode? takeoverNode = takeoversNode.AppendChild(takeoverElem);
            if (null == takeoverNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): AppendChild(takeoverNode) returned null");
               return false;
            }
            //--------------------------------------------
            if( false == CreateXmlMapItem(aXmlDocument, takeoverNode, takeover.Alien))
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): Create_XmlMapItem(Alien) returned false");
               return false;
            }
            if (false == CreateXmlMapItem(aXmlDocument, takeoverNode, takeover.Victim))
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): Create_XmlMapItem(Victim) returned false");
               return false;
            }
            //--------------------------------------------
            XmlElement? observationElem = aXmlDocument.CreateElement("Observers");
            if (null == observationElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): CreateElement(observationElem) returned null");
               return false;
            }
            observationElem.SetAttribute("count", takeover.Observers.Count.ToString());
            XmlNode? observationNode = takeoverNode.AppendChild(observationElem);
            if (null == observationNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): AppendChild(observationNode) returned null");
               return false;
            }
            for (int i=0; i < takeover.Observers.Count; i++)
            {
               IMapItem? observer = takeover.Observers[i];
               if( null == observer )
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): observer is null");
                  return false;
               }
               XmlElement? elem = aXmlDocument.CreateElement("Observer");
               if (null == elem)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): CreateElement(Observer) returned null");
                  return false;
               }
               elem.SetAttribute("name", observer.Name);
               XmlNode? node = observationNode.AppendChild(elem);
               if (null == node)
               {
                  Logger.Log(LogEnum.LE_ERROR, "CreateXml_AlienTakeovers(): AppendChild(takeoverNode) returned null");
                  return false;
               }
            }
         }
         return true;
      }
      private bool CreateXmlMapItemMoves(XmlDocument aXmlDocument, IMapItemMoves mapItemMoves)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): root is null");
            return false;
         }
         XmlElement? mapItemMovesElem = aXmlDocument.CreateElement("MapItemMoves");
         if (null == mapItemMovesElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): CreateElement(MapItemMoves) returned null");
            return false;
         }
         mapItemMovesElem.SetAttribute("count", mapItemMoves.Count.ToString());
         XmlNode? mapItemMovesNode = root.AppendChild(mapItemMovesElem);
         if (null == mapItemMovesNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): AppendChild(MapItemMoves) returned null");
            return false;
         }
         for (int i = 0; i < mapItemMoves.Count; ++i)
         {
            IMapItemMove? mim = mapItemMoves[i];
            if (null == mim)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): mim is null");
               return false;
            }
            XmlElement? mimElem = aXmlDocument.CreateElement("MapItemMove");
            if (null == mimElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): CreateElement(mimElem) returned null");
               return false;
            }
            mimElem.SetAttribute("value", mim.MapItem.Name);
            XmlNode? mimNode = mapItemMovesNode.AppendChild(mimElem);
            if (null == mimNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): AppendChild(MapItemMove) returned null");
               return false;
            }
            //--------------------------------------------
            if (false == CreateXmlMapItem(aXmlDocument, mimNode, mim.MapItem))
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): Create_XmlMapItem() returned null");
               return false;
            }
            //--------------------------------------------
            if (false == CreateXmlTerritory(aXmlDocument, mimNode, mim.OldTerritory))
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): Create_XmlTerritory(OldTerritory) returned false");
               return false;
            }
            //--------------------------------------------
            if (false == CreateXmlTerritory(aXmlDocument, mimNode, mim.NewTerritory))
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): Create_XmlTerritory(NewTerritory) returned false");
               return false;
            }
            //--------------------------------------------
            if (false == CreateXmlMapItemMovesBestPath(aXmlDocument, mimNode, mim.BestPath))
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemMoves(): CreateXmlMapItemMoveBestPath() returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlMapItemMovesBestPath(XmlDocument aXmlDocument, XmlNode parent, IMapPath? bestPath)
      {
         XmlElement? bestPathElem = aXmlDocument.CreateElement("BestPath");
         if (null == bestPathElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXmlMapItemMovesBestPath(): CreateElement(MapItemMoves) returned null");
            return false;
         }
         XmlNode? mapItemMovesNode = parent.AppendChild(bestPathElem);
         if (null == mapItemMovesNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXmlMapItemMovesBestPath(): AppendChild(MapItemMoves) returned null");
            return false;
         }
         if (null == bestPath)
         {
            bestPathElem.SetAttribute("value", "null"); // BestPath
            return true;
         }
         bestPathElem.SetAttribute("name", bestPath.Name);
         bestPathElem.SetAttribute("metric", bestPath.Metric.ToString("F2"));
         bestPathElem.SetAttribute("count", bestPath.Territories.Count.ToString());
         for (int i = 0; i < bestPath.Territories.Count; ++i)
         {
            ITerritory? t = bestPath.Territories[i];
            if (null == t)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXmlMapItemMovesBestPath(): t is null");
               return false;
            }
            XmlElement? tElem = aXmlDocument.CreateElement("Territory");
            if (null == tElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXmlMapItemMovesBestPath(): CreateElement(Territory) returned null");
               return false;
            }
            tElem.SetAttribute("name", t.ToString());
            XmlNode? tNode = mapItemMovesNode.AppendChild(tElem);
            if (null == tNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXmlMapItemMovesBestPath(): AppendChild(tNode) returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlMapItems(XmlDocument aXmlDocument, XmlNode parent, IMapItems mapItems, string attribute)
      {
         XmlElement? mapItemsElem = aXmlDocument.CreateElement("MapItems");
         if (null == mapItemsElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_MapItems(): CreateElement(MapItemsElem) returned null");
            return false;
         }
         mapItemsElem.SetAttribute("value", attribute);
         mapItemsElem.SetAttribute("count", mapItems.Count.ToString());
         XmlNode? mapItemsNode = parent.AppendChild(mapItemsElem);
         if (null == mapItemsNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_MapItems(): AppendChild(MapItemsNode) returned null");
            return false;
         }
         //--------------------------------
         foreach (IMapItem mi in mapItems)
         {
            if (false == CreateXmlMapItem(aXmlDocument, mapItemsNode, mi))
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_MapItems(): Create_XmlMapItem() returned false");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlMapItem(XmlDocument aXmlDocument, XmlNode parent, IMapItem? mi)
      {
         XmlElement? miElem = aXmlDocument.CreateElement("MapItem");
         if (null == miElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_MapItem(): CreateElement(miElem) returned null");
            return false;
         }
         XmlNode? miNode = parent.AppendChild(miElem);
         if (null == miNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_MapItem(): AppendChild(miNode) returned null");
            return false;
         }
         if (null == mi)
            miElem.SetAttribute("name", "Null");
         else
            miElem.SetAttribute("name", mi.Name);
         return true;
      }
      private bool CreateXmlStacks(XmlDocument aXmlDocument, IStacks stacks, string attribute)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stacks(): root is null");
            return false;
         }
         XmlElement? stacksElem = aXmlDocument.CreateElement("Stacks");
         if (null == stacksElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stacks(): CreateElement(Stacks) returned null");
            return false;
         }
         stacksElem.SetAttribute("value", attribute);
         stacksElem.SetAttribute("count", stacks.Count.ToString());
         XmlNode? stacksNode = root.AppendChild(stacksElem);
         if (null == stacksNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stacks(): AppendChild(Stacks) returned null");
            return false;
         }
         for (int i = 0; i < stacks.Count; ++i)
         {
            IStack? stack = stacks[i];
            if (null == stack)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stacks(): stack is null");
               return false;
            }
            stacksElem.SetAttribute("index", i.ToString());
            if ( false == CreateXmlStack(aXmlDocument, stacksNode, stack))
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stacks(): CreateXml_Stack returned null");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlStack(XmlDocument aXmlDocument, XmlNode parent, IStack? stack)
      {
         XmlElement? stackElem = aXmlDocument.CreateElement("Stack");
         if (null == stackElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stack(): CreateElement(stackElem) returned null");
            return false;
         }
         if( null == stack )
         {
            stackElem.SetAttribute("value", "Null");
            return true;
         }
         stackElem.SetAttribute("value", stack.Territory.ToString());
         XmlNode? stackNode = parent.AppendChild(stackElem);
         if (null == stackNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stack(): AppendChild(stackNode) returned null");
            return false;
         }
         //------------------------------------------
         XmlElement? elem = aXmlDocument.CreateElement("IsStacked");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stack(): CreateElement(IsStacked) returned false");
            return false;
         }
         elem.SetAttribute("value", stack.IsStacked.ToString());
         XmlNode? node = stackNode.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stack(): AppendChild(IsStacked) returned false");
            return false;
         }
         //------------------------------------------
         string? tName = stack.Territory.ToString();
         if( null == tName )
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stack(): tName=null");
            return false;
         }
         if (false == CreateXmlMapItems(aXmlDocument, stackNode, stack.MapItems, tName))
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_Stack(): CreateXml_MapItems() returned false");
            return false;
         }
         return true;
      }
      private bool CreateXmlTerritories(XmlDocument aXmlDocument, ITerritories territories, string listName)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlTerritories(): root is null");
            return false;
         }
         XmlElement? elem = aXmlDocument.CreateElement(listName);
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlTerritories(): CreateElement(Stacks) returned null");
            return false;
         }
         elem.SetAttribute("count", territories.Count.ToString());
         XmlNode? parentNode = root.AppendChild(elem);
         if (null == parentNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlTerritories(): AppendChild(parentNode) returned null");
            return false;
         }
         foreach (ITerritory t in territories)
         {
            if( false == CreateXmlTerritory(aXmlDocument, parentNode, t))
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_XmlTerritories(): Create_XmlTerritory() returned false");
               return false;
            }
         }
         return true;
      }
      private bool CreateXmlTerritory(XmlDocument aXmlDocument, XmlNode parent, ITerritory? t)
      {
         XmlElement? terrElem = aXmlDocument.CreateElement("Territory");  // name of territory
         if (null == terrElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlTerritory(): CreateElement(terrElem) returned null");
            return false;
         }
         XmlNode? territoryNode = parent.AppendChild(terrElem);
         if (null == territoryNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlTerritory(): AppendChild(territoryNode) returned null");
            return false;
         }
         if ( null == t )
            terrElem.SetAttribute("value", "Null");
         else
            terrElem.SetAttribute("value", t.ToString());
         return true;
      }
      private bool CreateXmlMapItemCombat(XmlDocument aXmlDocument, IMapItemCombat combat)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): root is null");
            return false;
         }
         XmlElement? elemParent = aXmlDocument.CreateElement("MapItemCombat");
         if (null == elemParent)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): CreateElement(MapItemCombat) returned null");
            return false;
         }
         XmlNode? parentNode = root.AppendChild(elemParent);
         if (null == parentNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): AppendChild(MapItemCombat) returned null");
            return false;
         }
         //------------------------------------------
         if (false == CreateXmlMapItems(aXmlDocument, parentNode, combat.Attackers, "Attackers"))
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): Create_XmlMapItems(Attackers) returned false");
            return false;
         }
         //------------------------------------------
         if (false == CreateXmlMapItems(aXmlDocument, parentNode, combat.Defenders, "Defenders"))
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): Create_XmlMapItems(Defenders) returned false");
            return false;
         }
         //------------------------------------------
         if (false == CreateXmlTerritory(aXmlDocument, parentNode, combat.Territory))
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): Create_XmlTerritory(combat.Territory) returned false");
            return false;
         }
         //------------------------------------------
         XmlElement? elem = aXmlDocument.CreateElement("Result");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): aXmlDocument.DocumentElement.LastChild=null for Result");
            return false;
         }
         elem.SetAttribute("value", combat.Result.ToString());
         XmlNode? node = parentNode.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): AppendChild(combat.Result) returned null");
            return false;
         }
         //------------------------------------------
         elem = aXmlDocument.CreateElement("DieRoll");
         if (null == elem)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): aXmlDocument.DocumentElement.LastChild=null for DieRoll");
            return false;
         }
         elem.SetAttribute("value", combat.DieRoll.ToString());
         node = parentNode.AppendChild(elem);
         if (null == node)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_XmlMapItemCombat(): AppendChild(combat.DieRoll) returned null");
            return false;
         }
         return true;
      }
      private bool CreateXmlEnteredHexes(XmlDocument aXmlDocument, List<EnteredHex> enteredHexes)
      {
         XmlNode? root = aXmlDocument.DocumentElement;
         if (null == root)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): root is null");
            return false;
         }
         XmlElement? enteredHexesElem = aXmlDocument.CreateElement("EnteredHexes");
         if (null == enteredHexesElem)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): CreateElement(EnteredHexes) returned null");
            return false;
         }
         enteredHexesElem.SetAttribute("count", enteredHexes.Count.ToString());
         XmlNode? enteredHexesNode = root.AppendChild(enteredHexesElem);
         if (null == enteredHexesNode)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): AppendChild(EnteredHexes) returned null");
            return false;
         }
         for (int i = 0; i < enteredHexes.Count; ++i)
         {
            EnteredHex enteredHex = enteredHexes[i];
            XmlElement? enteredHexElem = aXmlDocument.CreateElement("EnteredHex");  // name of territory
            if (null == enteredHexElem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): CreateElement(enteredHexElem) returned null");
               return false;
            }
            enteredHexElem.SetAttribute("value", enteredHex.Identifer.ToString());
            XmlNode? enteredHexNode = enteredHexesNode.AppendChild(enteredHexElem);
            if (null == enteredHexNode)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): AppendChild(enteredHexNode) returned null");
               return false;
            }
            //------------------------------------------
            XmlElement? elem = aXmlDocument.CreateElement("Date");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): CreateElement(Date) returned false");
               return false;
            }
            elem.SetAttribute("value", enteredHex.Date);
            XmlNode? node = enteredHexNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): AppendChild(Date) returned false");
               return false;
            }
            //------------------------------------------
            elem = aXmlDocument.CreateElement("Time");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): CreateElement(Time) returned false");
               return false;
            }
            elem.SetAttribute("value", enteredHex.Time);
            node = enteredHexNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): AppendChild(Time) returned false");
               return false;
            }
            //------------------------------------------
            elem = aXmlDocument.CreateElement("TerritoryName");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): CreateElement(TerritoryName) returned false");
               return false;
            }
            elem.SetAttribute("value", enteredHex.TerritoryName);
            node = enteredHexNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): AppendChild(TerritoryName) returned false");
               return false;
            }
            //------------------------------------------
            elem = aXmlDocument.CreateElement("MapPoint");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): CreateElement(MapPoint) returned false");
               return false;
            }
            elem.SetAttribute("X", enteredHex.MapPoint.X.ToString());
            elem.SetAttribute("Y", enteredHex.MapPoint.Y.ToString());
            node = enteredHexNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): AppendChild(MapPoint) returned false");
               return false;
            }
            //------------------------------------------
            elem = aXmlDocument.CreateElement("ColorAction");
            if (null == elem)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): CreateElement(ColorAction) returned false");
               return false;
            }
            elem.SetAttribute("value", enteredHex.ColorAction.ToString());
            node = enteredHexNode.AppendChild(elem);
            if (null == node)
            {
               Logger.Log(LogEnum.LE_ERROR, "CreateXml_EnteredHexes(): AppendChild(ColorAction) returned false");
               return false;
            }
         }
         return true;
      }
   }
}
