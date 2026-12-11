using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Design.Behavior;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml.Linq;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using Image = System.Windows.Controls.Image;
using Label = System.Windows.Controls.Label;
using MessageBox = System.Windows.MessageBox;
using Point = System.Windows.Point;


namespace PleasantvilleGame
{
   public class PlayerUnitTest : IUnitTest
   {
      private static Double theEllipseDiameter = 20;
      private static Double theEllipseOffset = theEllipseDiameter / 2.0;
      private IGameInstance? myGameInstance = null;
      private IGameEngine? myGameEngine = null;
      private CanvasImageViewer? myCanvasImageViewer = null;
      private Canvas? myCanvasMain = null;
      private DockPanel? myDockPanelTop = null;
      private ScrollViewer? myScrollViewerCanvas = null;
      private readonly FontFamily myFontFam = new FontFamily("Tahoma");
      //--------------------------------------------------------------------
      private int myIndexName = 0;
      private List<string> myHeaderNames = new List<string>();
      private List<string> myCommandNames = new List<string>();
      public bool CtorError { get; } = false;
      public string HeaderName { get { return myHeaderNames[myIndexName]; } }
      public string CommandName { get { return myCommandNames[myIndexName]; } }
      //--------------------------------------------------------------------
      public PlayerUnitTest(DockPanel dp, IGameInstance gi, CanvasImageViewer civ, GameViewerWindow gvw, IGameEngine? ge)
      {
         //------------------------------------
         myIndexName = 0;
         myHeaderNames.Add("09-Centers");
         myHeaderNames.Add("09-GetShortestRandomPath");
         myHeaderNames.Add("09-GetTerritoriesOfInterest");
         myHeaderNames.Add("09-GetMapItemsOfInterest");
         myHeaderNames.Add("09-CreateZebulonGuardMoves");
         myHeaderNames.Add("09-AddReduceStackingMoves");
         myHeaderNames.Add("09-AddMoveAwayFromControlled");
         myHeaderNames.Add("09-AddAlienControlledMoves");
         myHeaderNames.Add("09-AddUncontrolledMoves");
         myHeaderNames.Add("09-CreateMoves");
         myHeaderNames.Add("09-Finalize");

         myCommandNames.Add("00-Show Centers");
         myCommandNames.Add("01-GetShortestRandomPath");
         myCommandNames.Add("02-GetTerritoriesOfInterest");
         myCommandNames.Add("03-GetMapItemsOfInterest");
         myCommandNames.Add("04-CreateZebulonGuardMoves");
         myCommandNames.Add("05-AddReduceStackingMoves");
         myCommandNames.Add("06-AddMoveAwayFromControlled");
         myCommandNames.Add("07-AddAlienControlledMoves");
         myCommandNames.Add("08-AddUncontrolledMoves");
         myCommandNames.Add("09-CreateMoves");
         myCommandNames.Add("10-Cleanup");
         //------------------------------------
         if (null == gi)
         {
            Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest(): gi=null");
            CtorError = true;
            return;
         }
         myGameInstance = gi;
         //------------------------------------
         if (null == ge)
         {
            Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest(): ge=null");
            CtorError = true;
            return;
         }
         myGameEngine = ge;
         //------------------------------------
         if (null == civ)
         {
            Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest(): civ=null");
            CtorError = true;
            return;
         }
         myCanvasImageViewer = civ;
         //------------------------------------
         if (null == dp)
         {
            Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest(): dp=null");
            CtorError = true;
            return;
         }
         myDockPanelTop = dp;
         //------------------------------------
         foreach (UIElement ui0 in dp.Children)
         {
            if (ui0 is DockPanel dockPanelInside) // DockPanel showing main play area
            {
               foreach (UIElement ui1 in dockPanelInside.Children)
               {
                  if (ui1 is ScrollViewer)
                  {
                     myScrollViewerCanvas = (ScrollViewer)ui1;
                     if (myScrollViewerCanvas.Content is Canvas)
                        myCanvasMain = (Canvas)myScrollViewerCanvas.Content;  // Find the Canvas in the visual tree
                  }
               }
            }
         }
         if (null == myCanvasMain) // log error and return if canvas not found
         {
            Logger.Log(LogEnum.LE_ERROR, "TableMgrUnitTest(): myCanvas=null");
            CtorError = true;
            return;
         }
      }
      public bool Command(ref IGameInstance gi) // Performs function based on CommandName string
      {
         if( null == myGameEngine )
         {
            Logger.Log(LogEnum.LE_ERROR, "Command(): myGameEngine=null");
            return false;
         }
         if (null == myGameInstance)
         {
            Logger.Log(LogEnum.LE_ERROR, "Command(): myGameInstance=null");
            return false;
         }
         if (null == myCanvasImageViewer)
         {
            Logger.Log(LogEnum.LE_ERROR, "Command(): myCanvasImageViewer=null");
            return false;
         }
         if (null == myDockPanelTop)
         {
            Logger.Log(LogEnum.LE_ERROR, "Command(): myDockPanelTop=null");
            return false;
         }
         if (null == myScrollViewerCanvas)
         {
            Logger.Log(LogEnum.LE_ERROR, "Command(): myScrollViewerCanvas=null");
            return false;
         }
         if (null == myCanvasMain)
         {
            Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): myCanvas=null");
            return false;
         }
         //=========================================================
         if (CommandName == myCommandNames[0])
         {
            if (false == Reset(gi))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): Reset() returned false");
               return false;
            }
            IMapItem? mi2 = gi.Stacks.FindMapItem(TableMgr.MINSTER);
            if (null == mi2)
            {
               Logger.Log(LogEnum.LE_ERROR, "Command(): unable to find mi=" + TableMgr.MINSTER);
               return false;
            }
            ITerritories territoriesToDisplay2 = Territory.GetTerritoriesWithinRange(mi2.TerritoryCurrent, mi2.Movement);
            if (false == CreateEllipsesForDisplay(territoriesToDisplay2, 1))
            {
               Logger.Log(LogEnum.LE_ERROR, "TerritoryCreateUnitTest.Command(): CreateEllipsesForDisplay() returned false");
               return false;
            }
            //--------------------------------------------
            IMapItem? mi3 = gi.Stacks.FindMapItem(TableMgr.WAR_VET);
            if (null == mi3)
            {
               Logger.Log(LogEnum.LE_ERROR, "Command(): unable to find mi=" + TableMgr.WAR_VET);
               return false;
            }
            ITerritories territoriesToDisplay3 = Territory.GetTerritoriesWithinRange(mi3.TerritoryCurrent, mi3.Movement);
            if (false == CreateEllipsesForDisplay(territoriesToDisplay3, 2))
            {
               Logger.Log(LogEnum.LE_ERROR, "TerritoryCreateUnitTest.Command(): CreateEllipsesForDisplay() returned false");
               return false;
            }
            //--------------------------------------------
            IMapItem? mi4 = gi.Stacks.FindMapItem(TableMgr.HOTEL_OWNER);
            if (null == mi4)
            {
               Logger.Log(LogEnum.LE_ERROR, "Command(): unable to find mi=" + TableMgr.WAR_VET);
               return false;
            }
            ITerritories territoriesToDisplay4 = Territory.GetTerritoriesWithinRange(mi4.TerritoryCurrent, mi4.Movement);
            if (false == CreateEllipsesForDisplay(territoriesToDisplay4, 3))
            {
               Logger.Log(LogEnum.LE_ERROR, "TerritoryCreateUnitTest.Command(): CreateEllipsesForDisplay() returned false");
               return false;
            }
            //--------------------------------------------
            IMapPoint mpCenterControlled = Territory.GetCenterPointControlled(gi.Stacks);
            CreateEllipse(mpCenterControlled, Utilities.theTownControlledBrush);
            IMapPoint mpCenterAlien = Territory.GetCenterPointAlien(gi.Stacks );
            CreateEllipse(mpCenterAlien, Utilities.theAlienControlledBrush);
         }
         //=========================================================
         else if (CommandName == myCommandNames[1])
         {
            if (false == Reset(gi))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): Reset() returned false");
               return false;
            }
            IMapItem? mi0 = gi.Stacks.FindMapItem(TableMgr.HOTEL_OWNER);
            if (null == mi0)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): mi0=null ");
               return false;
            }
            //-------------------------
            IMapPath? path = Territory.GetShortestRandomPath(Territories.theTerritories, mi0.TerritoryCurrent, gi.Zebulon.TerritoryCurrent, mi0.Movement);
            if (null == path)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): Get_TerritoryCount() returned ERROR");
               return false;
            }
            MessageBox.Show("Count=" + path.Territories.Count.ToString() + " " + mi0.TerritoryCurrent.ToString() + "->" + gi.Zebulon.TerritoryCurrent.ToString());
         }
         //=========================================================
         else if (CommandName == myCommandNames[2])
         {
            if (false == Reset(gi))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): Reset() returned false");
               return false;
            }
            IMapItem? mi0 = gi.Stacks.FindMapItem(TableMgr.HOTEL_OWNER);
            if (null == mi0)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): mi0=null ");
               return false;
            }
            //-------------------------
            IMapItem? mi1 = gi.Stacks.FindMapItem(TableMgr.MINSTER);
            if (null == mi1)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): mi1=null ");
               return false;
            }
            ITerritories territoriesToDisplay1 = Territory.GetTerritoriesOfInterest(mi0, mi1, false);
            if (false == CreateEllipsesForDisplay(territoriesToDisplay1, 1))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): CreateEllipsesForDisplay() returned false");
               return false;
            }
            //-------------------------
            IMapItem? mi2 = gi.Stacks.FindMapItem(TableMgr.WAR_VET);
            if (null == mi2)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): mi1=null ");
               return false;
            }
            ITerritories territoriesToDisplay2 = Territory.GetTerritoriesOfInterest(mi0, mi2, false);
            if (false == CreateEllipsesForDisplay(territoriesToDisplay2, 2))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): CreateEllipsesForDisplay() returned false");
               return false;
            }
            //-------------------------
            ITerritories territoriesToDisplay3 = territoriesToDisplay1.And(territoriesToDisplay2);
            if (false == CreateEllipsesForDisplay(territoriesToDisplay3, 3))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): CreateEllipsesForDisplay() returned false");
               return false;
            }
         }
         //=========================================================
         else if (CommandName == myCommandNames[3])
         {
            DeleteEllipsesAndLabels();
            IMapItem? mi0 = gi.Stacks.FindMapItem(TableMgr.JUDGE);
            if (null == mi0)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): mi0=null ");
               return false;
            }
            IMapItems closeMapItems = Territory.GetMapItemsOfInterest(gi.Stacks, Territories.theTerritories, mi0); // MapItems this mapitem can move to
            ITerritories territoriesToDisplay = new Territories();
            foreach(IMapItem mi in closeMapItems)
               territoriesToDisplay.Add(mi.TerritoryCurrent);
            if (false == CreateEllipsesForDisplay(territoriesToDisplay, 1))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): CreateEllipsesForDisplay() returned false");
               return false;
            }
         }
         //=========================================================
         else if (CommandName == myCommandNames[4])
         {
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE, "PlayerUnitTest.Command():  =================================================================================================================");
            IMetricAlienMoves moves = new MetricAlienMoves();
            IStacks newStacks = gi.Stacks.Clone();
            PlayerAlienComputerMoveMgr moveMgr = new PlayerAlienComputerMoveMgr();
            WeightingFactor wf = new WeightingFactor();
            CenterPointData cpd = new CenterPointData(gi.Stacks);
            if (true == cpd.myIsCtorError)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(6): CenterPointData() returned error");
               return false;
            }
            if (false == moveMgr.CreateZebulonGuardMoves(wf, cpd, newStacks, ref moves))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command():  AddReduceStackingMoves() returned false");
               return false;
            }
            //-------------------------
            IMapItemMoves mapItemMoves = new MapItemMoves();
            moves = moves.Sort();
            int total = Math.Min(5, moves.Count);
            for(int i=0; i<total;i++)
            {
               IMetricAlienMove? mam = moves[i];
               if( null == mam )
               {
                  Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command():  mam=null");
                  return false;
               }
               mam.MovingMapItem.MovementUsed = 0;
               mam.MovingMapItem.TerritoryCurrent = mam.MovingMapItem.TerritoryStarting;
               IMapItemMove? mim = gi.CreateMapItemMove(mam.MovingMapItem, mam.TargetTerritory);
               if (null == mim)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Perform_AlienMovement(): mim=" + null);
                  return false;
               }
               mapItemMoves.Add(mim);
            }
            gi.MapItemMoves = mapItemMoves;
            GameAction outAction = GameAction.AlienMovementTownsShow;
            myGameEngine.PerformAction(ref gi, ref outAction);
         }
         //=========================================================
         else if (CommandName == myCommandNames[5])
         {
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE, "PlayerUnitTest.Command(5):  =================================================================================================================");
            IMetricAlienMoves moves = new MetricAlienMoves();
            IStacks newStacks = gi.Stacks.Clone();
            PlayerAlienComputerMoveMgr moveMgr = new PlayerAlienComputerMoveMgr();
            WeightingFactor wf = new WeightingFactor();
            CenterPointData cpd = new CenterPointData(gi.Stacks);
            if (true == cpd.myIsCtorError)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(5): CenterPointData() returned error");
               return false;
            }
            if (false == moveMgr.AddReduceStackingMoves(wf, cpd, ref newStacks, ref moves))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command():  AddReduceStackingMoves() returned false");
               return false;
            }
            //-------------------------
            IMapItemMoves mapItemMoves = new MapItemMoves();
            moves = moves.Sort();
            foreach (IMetricAlienMove mam in moves)
            {
               mam.MovingMapItem.MovementUsed = 0;
               mam.MovingMapItem.TerritoryCurrent = mam.MovingMapItem.TerritoryStarting;
               IMapItemMove? mim = gi.CreateMapItemMove(mam.MovingMapItem, mam.TargetTerritory);
               if (null == mim)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Perform_AlienMovement(): mim=" + null);
                  return false;
               }
               mapItemMoves.Add(mim);
            }
            gi.MapItemMoves = mapItemMoves;
            GameAction outAction = GameAction.AlienMovementTownsShow;
            myGameEngine.PerformAction(ref gi, ref outAction);
         }
         //=========================================================
         else if (CommandName == myCommandNames[6])
         {
            if (false == Reset(gi))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): Reset() returned false");
               return false;
            }
            IMapItem? mi0 = gi.Stacks.FindMapItem(TableMgr.HOTEL_OWNER);
            if (null == mi0)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi0=null ");
               return false;
            }
            mi0.IsAlienKnown = true;
            //-------------------------
            IMapItem? mi1 = gi.Stacks.FindMapItem(TableMgr.MAITRE_D);
            if (null == mi1)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi1=null ");
               return false;
            }
            mi1.IsAlienKnown = true;
            if (false == TableMgr.MovePerson(gi, TableMgr.MAITRE_D, "HotelAndRestaurant_0"))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): MovePerson() failed for mi=" + TableMgr.MAITRE_D);
               return false;
            }
            //-------------------------
            IMapItem? mi2 = gi.Stacks.FindMapItem(TableMgr.WAITRESS);
            if (null == mi2)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi2=null ");
               return false;
            }
            mi2.IsAlienKnown = true;
            if (false == TableMgr.MovePerson(gi, TableMgr.WAITRESS, "HotelAndRestaurant_0"))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): MovePerson() failed for mi=" + TableMgr.WAITRESS);
               return false;
            }
            //-------------------------
            IMapItem? mi4 = gi.Stacks.FindMapItem(TableMgr.MAID);
            if (null == mi4)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi4=null ");
               return false;
            }
            mi4.IsAlienKnown = true;
            if (false == TableMgr.MovePerson(gi, TableMgr.MAID, "HotelAndRestaurant_0"))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): MovePerson() failed for mi=" + TableMgr.MAID);
               return false;
            }
            //-------------------------
            IMapItem? mi5 = gi.Stacks.FindMapItem(TableMgr.BANK_PRESIDENT);
            if (null == mi5)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi5=null ");
               return false;
            }
            mi5.IsAlienKnown = true;
            if (false == TableMgr.MovePerson(gi, TableMgr.BANK_PRESIDENT, "HotelAndRestaurant_0"))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): MovePerson() failed for mi=" + TableMgr.BANK_PRESIDENT);
               return false;
            }
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE, "PlayerUnitTest.Command(6):  =================================================================================================================");
            IMetricAlienMoves moves = new MetricAlienMoves();
            IStacks newStacks = gi.Stacks.Clone();
            PlayerAlienComputerMoveMgr moveMgr = new PlayerAlienComputerMoveMgr();
            WeightingFactor wf = new WeightingFactor();
            CenterPointData cpd = new CenterPointData(gi.Stacks);
            if (true == cpd.myIsCtorError)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(6): CenterPointData() returned error");
               return false;
            }
            if (false == moveMgr.AddMoveAwayFromControlledMoves(wf, cpd, ref newStacks, ref moves))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command():  AddMoveAwayFromControlledMoves() returned false");
               return false;
            }
            //-------------------------
            IMapItemMoves mapItemMoves = new MapItemMoves();
            moves = moves.Sort();
            foreach (IMetricAlienMove mam in moves)
            {
               mam.MovingMapItem.MovementUsed = 0;
               mam.MovingMapItem.TerritoryCurrent = mam.MovingMapItem.TerritoryStarting;
               IMapItemMove? mim = gi.CreateMapItemMove(mam.MovingMapItem, mam.TargetTerritory);
               if (null == mim)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Perform_AlienMovement(): mim=" + null);
                  return false;
               }
               mapItemMoves.Add(mim);
            }
            gi.MapItemMoves = mapItemMoves;
            GameAction outAction = GameAction.AlienMovementTownsShow;
            myGameEngine.PerformAction(ref gi, ref outAction);         
         }
         //=========================================================
         else if (CommandName == myCommandNames[7])
         {
            IMetricAlienMoves moves = new MetricAlienMoves();
            IStacks newStacks = gi.Stacks.Clone();
            PlayerAlienComputerMoveMgr moveMgr = new PlayerAlienComputerMoveMgr();
            WeightingFactor wf = new WeightingFactor();
            CenterPointData cpd = new CenterPointData(gi.Stacks);
            if (true == cpd.myIsCtorError)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(6): CenterPointData() returned error");
               return false;
            }
            if (false == moveMgr.AddAlienControlledMoves(wf, cpd, ref newStacks, ref moves))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command():  AddMoveAwayFromControlledMoves() returned false");
               return false;
            }
            //-------------------------
            IMapItemMoves mapItemMoves = new MapItemMoves();
            moves = moves.Sort();
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE, "PlayerUnitTest.Command(3): +++++++++++++++++++++++++++++++++++++++++++++++++++++++");
            foreach (IMetricAlienMove mam in moves)
               Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE, "PlayerUnitTest.Command(3): " + mam.ToString());
            foreach (IMetricAlienMove mam in moves)
            {
               mam.MovingMapItem.MovementUsed = 0;
               mam.MovingMapItem.TerritoryCurrent = mam.MovingMapItem.TerritoryStarting;
               IMapItemMove? mim = gi.CreateMapItemMove(mam.MovingMapItem, mam.TargetTerritory);
               if (null == mim)
               {
                  Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): mim=" + null);
                  return false;
               }
               mapItemMoves.Add(mim);
            }
            gi.MapItemMoves = mapItemMoves.Shuffle(); ;
            GameAction outAction = GameAction.AlienMovementTownsShow;
            myGameEngine.PerformAction(ref gi, ref outAction);
         }
         //=========================================================
         else if (CommandName == myCommandNames[8])
         {
            IMetricAlienMoves moves = new MetricAlienMoves();
            IStacks newStacks = gi.Stacks.Clone();
            PlayerAlienComputerMoveMgr moveMgr = new PlayerAlienComputerMoveMgr();
            WeightingFactor wf = new WeightingFactor();
            CenterPointData cpd = new CenterPointData(gi.Stacks);
            if (true == cpd.myIsCtorError)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(8): CenterPointData() returned error");
               return false;
            }
            if (false == moveMgr.AddUncontrolledMoves(wf, cpd, ref newStacks, ref moves))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command():  AddMoveAwayFromControlledMoves() returned false");
               return false;
            }
            //-------------------------
            IMapItemMoves mapItemMoves = new MapItemMoves();
            moves = moves.Sort();
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE, "PlayerUnitTest.Command(4): +++++++++++++++++++++++++++++++++++++++++++++++++++++++");
            foreach (IMetricAlienMove mam in moves)
               Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE, "PlayerUnitTest.Command(4): " + mam.ToString());
            foreach (IMetricAlienMove mam in moves)
            {
               mam.MovingMapItem.MovementUsed = 0;
               mam.MovingMapItem.TerritoryCurrent = mam.MovingMapItem.TerritoryStarting;
               IMapItemMove? mim = gi.CreateMapItemMove(mam.MovingMapItem, mam.TargetTerritory);
               if (null == mim)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Perform_AlienMovement(): mim=" + null);
                  return false;
               }
               mapItemMoves.Add(mim);
               if (5 < mapItemMoves.Count)
                  break;
            }
            gi.MapItemMoves = mapItemMoves.Shuffle();
            GameAction outAction = GameAction.AlienMovementTownsShow;
            myGameEngine.PerformAction(ref gi, ref outAction);
         }
         //=========================================================
         else if (CommandName == myCommandNames[9])
         {
            PlayerAlienComputerMoveMgr moveMgr = new PlayerAlienComputerMoveMgr();
            if( false == moveMgr.CreateMoves(gi))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): Reset() returned false");
               return false;
            }
            GameAction outAction = GameAction.AlienMovementTownsShow;
            myGameEngine.PerformAction(ref gi, ref outAction);
         }
         //=========================================================
         else
         {
            if (false == Cleanup(ref gi))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.Command(): Cleanup() returned false");
               return false;
            }
         }
         return true;
      }
      public bool NextTest(ref IGameInstance gi) // Move to the next test in this class's unit tests
      {
         if (null == myCanvasMain)
         {
            Logger.Log(LogEnum.LE_ERROR, "NextTest(): myCanvas=null");
            return false;
         }
         if (false == Reset(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): Reset() returned false");
            return false;
         }
         if (HeaderName == myHeaderNames[0])
         {
            ++myIndexName;
         }
         else if (HeaderName == myHeaderNames[1])
         {
            ++myIndexName;
         }
         else if (HeaderName == myHeaderNames[2])
         {
            ++myIndexName;
            IMapItem? mi0 = gi.Stacks.FindMapItem(TableMgr.JUDGE);
            if (null == mi0)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi0=null ");
               return false;
            }
            if (false == TableMgr.MovePerson(gi, TableMgr.JUDGE, "MachineShop_3"))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): MovePerson() failed for mi=" + TableMgr.WAR_VET);
               return false;
            }
            //-------------------------
            IMapItem? mi1 = gi.Stacks.FindMapItem(TableMgr.MAITRE_D);
            if (null == mi1)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi1=null ");
               return false;
            }
            if (false == TableMgr.MovePerson(gi, TableMgr.MAITRE_D, "HotelAndRestaurant_3"))
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): MovePerson() failed for mi=" + TableMgr.WAR_VET);
               return false;
            }
         }
         else if (HeaderName == myHeaderNames[3])
         {
            ++myIndexName;
            IMapItem? mi0 = gi.Stacks.FindMapItem(TableMgr.HOTEL_OWNER);
            if (null == mi0)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi0=null ");
               return false;
            }
            gi.AddKnownAlien(mi0);
            //-------------------------
            IMapItem? mi1 = gi.Stacks.FindMapItem(TableMgr.MAITRE_D);
            if (null == mi1)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi1=null ");
               return false;
            }
            gi.AddKnownAlien(mi1);
            //-------------------------
            IMapItem? mi2 = gi.Stacks.FindMapItem(TableMgr.WAITRESS);
            if (null == mi2)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi2=null ");
               return false;
            }
            gi.AddKnownAlien(mi2);
            //-------------------------
            IMapItem? mi4 = gi.Stacks.FindMapItem(TableMgr.MAID);
            if (null == mi4)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi4=null ");
               return false;
            }
            gi.AddKnownAlien(mi4);
            //-------------------------
            IMapItem? mi5 = gi.Stacks.FindMapItem(TableMgr.BANK_PRESIDENT);
            if (null == mi5)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi5=null ");
               return false;
            }
            gi.AddKnownAlien(mi5);
            //-------------------------
            IMapItem? mi6 = gi.Stacks.FindMapItem(TableMgr.DOCTOR);
            if (null == mi6)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi6=null ");
               return false;
            }
            gi.AddKnownAlien(mi6);
            //-------------------------
            IMapItem? mi7 = gi.Stacks.FindMapItem(TableMgr.TELLER);
            if (null == mi7)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi7=null ");
               return false;
            }
            gi.AddKnownAlien(mi7);
            //-------------------------
            IMapItem? mi8 = gi.Stacks.FindMapItem(TableMgr.FIRE_CHIEF);
            if (null == mi8)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi7=null ");
               return false;
            }
            gi.AddKnownAlien(mi8);
            //-------------------------
            IMapItem? mi9 = gi.Stacks.FindMapItem(TableMgr.VET);
            if (null == mi9)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): mi7=null ");
               return false;
            }
            gi.AddKnownAlien(mi9);
            //-------------------------
            //if (false == TableMgr.MovePerson(gi, "Zebulon", "HotelAndRestaurant_3"))
            //{
            //   Logger.Log(LogEnum.LE_ERROR, "PlayerUnitTest.NextTest(): MovePerson() failed for mi=Zebulon");
            //   return false;
            //}
         }
         else if (HeaderName == myHeaderNames[4])
         {
            ++myIndexName;
         }
         else if (HeaderName == myHeaderNames[5])
         {
            ++myIndexName;
         }
         else if (HeaderName == myHeaderNames[6])
         {
            ++myIndexName;
         }
         else if (HeaderName == myHeaderNames[7])
         {
            ++myIndexName;
         }
         else if (HeaderName == myHeaderNames[8])
         {
            ++myIndexName;
         }
         else if (HeaderName == myHeaderNames[9])
         {
            ++myIndexName;
         }
         else
         {
            if (false == Cleanup(ref gi))
            {
               Logger.Log(LogEnum.LE_ERROR, "NextTest(): Cleanup() return falsed");
               return false;
            }
         }
         return true;
      }
      public bool Cleanup(ref IGameInstance gi) // Remove an elipses from the canvas and save off Territories.xml file
      {
         if (null == myCanvasMain)
         {
            Logger.Log(LogEnum.LE_ERROR, "Cleanup(): myCanvas=null");
            return false;
         }
         //--------------------------------------------------
         // Remove any existing UI elements from the Canvas
         List<UIElement> elements = new List<UIElement>();
         foreach (UIElement ui in myCanvasMain.Children)
         {
            if (ui is Image img)
            {
               if (true == img.Name.Contains("Canvas"))
                  continue;
               elements.Add(ui);
            }
            else if (ui is Polygon polygon)
               elements.Add(ui);
            else if (ui is Polyline polyline)
               elements.Add(ui);
            else if (ui is Ellipse ellipse)
               elements.Add(ui);
            else if (ui is TextBlock tb)
               elements.Add(ui);
         }
         foreach (UIElement ui1 in elements)
            myCanvasMain.Children.Remove(ui1);
         //--------------------------------------------------
         ++gi.GameTurn;
         System.Windows.Application.Current.Shutdown();
         return true;
      }
      //--------------------------------------------------------------------
      private bool DeleteEllipsesAndLabels()
      {
         if (null == myCanvasMain)
         {
            Logger.Log(LogEnum.LE_ERROR, "DeleteEllipses(): myCanvasMain=null");
            return false;
         }
         List<UIElement> results1 = new List<UIElement>();
         foreach (UIElement ui in myCanvasMain.Children)
         {
            if (ui is Ellipse)
               results1.Add(ui);
            if (ui is Label)
               results1.Add(ui);
         }
         foreach (UIElement ui1 in results1)
            myCanvasMain.Children.Remove(ui1);
         return true;
      }
      private void CreateEllipse(IMapPoint mp, System.Windows.Media.Brush brush)
      {
         if (null == myCanvasMain)
         {
            Logger.Log(LogEnum.LE_ERROR, "CreateEllipse(): myCanvas=null");
            return;
         }
         Ellipse aEllipse = new Ellipse
         {
            Fill = brush,
            StrokeThickness = 1,
            Stroke = brush,
            Width = 20,
            Height = 20
         };
         Canvas.SetLeft(aEllipse, mp.X- theEllipseOffset);
         Canvas.SetTop(aEllipse, mp.Y- theEllipseOffset);
         Canvas.SetZIndex(aEllipse, 10000);
         myCanvasMain.Children.Add(aEllipse);
      }
      private bool CreateEllipsesForDisplay(ITerritories territories, int colorIndex)
      {
         if (null == myCanvasMain)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_EllipsesForDisplay(): myCanvasMain=null");
            return false;
         }
         System.Windows.Media.Color color;
         switch (colorIndex)
         {
            case 0:
               color = System.Windows.Media.Color.FromArgb(100, 100, 100, 0);
               break;
            case 1:
               color = Colors.DeepPink;
               break;
            case 2:
               color = Colors.Purple;
               break;
            case 3:
               color = Colors.White;
               break;
            default:
               Logger.Log(LogEnum.LE_ERROR, "Create_EllipsesForDisplay(): Reach Default colorindex=" + colorIndex.ToString());
               return false;
         }
         SolidColorBrush aSolidColorBrush0 = new SolidColorBrush { Color = color }; // nearly transparent but slightly colored
         foreach (Territory t in territories)
         {
            Ellipse aEllipse = new Ellipse() { Name = t.ToString() };
            aEllipse.Fill = aSolidColorBrush0;
            aEllipse.StrokeThickness = 1;
            aEllipse.Stroke = aSolidColorBrush0;
            aEllipse.Width = theEllipseDiameter;
            aEllipse.Height = theEllipseDiameter;
            System.Windows.Point p = new System.Windows.Point(t.CenterPoint.X, t.CenterPoint.Y);
            p.X -= (theEllipseOffset + colorIndex * 3);
            p.Y -= (theEllipseOffset + colorIndex * 3);
            myCanvasMain.Children.Add(aEllipse);
            Canvas.SetLeft(aEllipse, p.X);
            Canvas.SetTop(aEllipse, p.Y);
            Canvas.SetZIndex(aEllipse, 10000);
         }
         return true;
      }
      private bool CreateLabelsForDisplay(ITerritories territories, int colorIndex)
      {
         if (null == myCanvasMain)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_EllipsesForDisplay(): myCanvasMain=null");
            return false;
         }
         System.Windows.Media.Color color;
         switch (colorIndex)
         {
            case 0:
               color = System.Windows.Media.Color.FromArgb(100, 100, 100, 0);
               break;
            case 1:
               color = Colors.DeepPink;
               break;
            case 2:
               color = Colors.Purple;
               break;
            case 3:
               color = Colors.White;
               break;
            default:
               Logger.Log(LogEnum.LE_ERROR, "Create_EllipsesForDisplay(): Reach Default colorindex=" + colorIndex.ToString());
               return false;
         }
         SolidColorBrush aSolidColorBrush0 = new SolidColorBrush { Color = color }; // nearly transparent but slightly colored
         int randomNum = Utilities.RandomGenerator.Next(12);
         foreach (Territory t in territories)
         {
            System.Windows.Point p = new System.Windows.Point(t.CenterPoint.X, t.CenterPoint.Y);
            Label aLabel = new Label() { Foreground = aSolidColorBrush0, FontFamily = myFontFam, FontWeight = FontWeights.Bold, FontSize = 12, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Content = t.ToString() };
            p.X -= (theEllipseOffset + randomNum);
            p.Y -= (theEllipseOffset + randomNum);
            myCanvasMain.Children.Add(aLabel);
            Canvas.SetLeft(aLabel, p.X);
            Canvas.SetTop(aLabel, p.Y);
            Canvas.SetZIndex(aLabel, 10000);
         }
         return true;
      }
      private bool Reset(IGameInstance gi)
      {
         if (null == myGameEngine)
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset(): myGameEngine=null");
            return false;
         }
         GameAction outAction = GameAction.UpdateMainCanvasClear;
         myGameEngine.PerformAction(ref gi, ref outAction);
         //--------------------------------------------
         //if (false == CreateLabelsForDisplay(Territories.theTerritories, 1))
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Reset(): CreateLabelsForDisplay() returned false");
         //   return false;
         //}
         //--------------------------------------------
         gi.MapItemMoves.Clear();
         gi.Stacks.Clear();
         if (false == TableMgr.CreateTownspeople(gi)) // Create in known locations
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset(): CreateTownspeople() returned false");
            return false;
         }
         //--------------------------------------------
         string startingHq = StartingHqMgr.GetStartingHqTerritory();
         ITerritory? tZebutonStart = Territories.theTerritories.Find(startingHq);
         if (null == tZebutonStart)
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset(): zTerritory=null");
            return false;
         }
         gi.Zebulon.TerritoryCurrent = gi.Zebulon.TerritoryStarting = tZebutonStart;
         gi.Zebulon.Location = Territory.GetRandomPointBoundingRect(tZebutonStart, gi.Zebulon.Zoom * Utilities.theMapItemOffset);
         //--------------------------------------------
         IMapItem? mi0 = gi.Stacks.FindMapItem(TableMgr.WIFE);
         if (null == mi0)
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset(): unable to find mi=" + TableMgr.WIFE);
            return false;
         }
         gi.AddUnknownAlien(mi0);
         IMapItem? mi1 = gi.Stacks.FindMapItem(TableMgr.SHERIFF);
         if (null == mi1)
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset(): unable to find mi=" + TableMgr.SHERIFF);
            return false;
         }
         gi.AddUnknownAlien(mi1);
         //--------------------------------------------
         IMapItem? mi2 = gi.Stacks.FindMapItem(TableMgr.MINSTER);
         if (null == mi2)
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset(): unable to find mi=" + TableMgr.MINSTER);
            return false;
         }
         gi.AddControlled(mi2);
         IMapItem? mi3 = gi.Stacks.FindMapItem(TableMgr.WAR_VET);
         if (null == mi3)
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset(): unable to find mi=" + TableMgr.WAR_VET);
            return false;
         }
         gi.AddControlled(mi3);
         if( false == TableMgr.MovePerson(gi, TableMgr.WAR_VET, "Grass_86"))
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset(): MovePerson() failed for mi=" + TableMgr.WAR_VET);
            return false;
         }
         outAction = GameAction.UpdateMainCanvas;
         myGameEngine.PerformAction(ref gi, ref outAction);
         return true;
      }
   }
}
