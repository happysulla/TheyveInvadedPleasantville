using Google.Protobuf.WellKnownTypes;
using PleasantvilleGame.Networking;
using System;
using System.Diagnostics.Eventing.Reader;
using System.DirectoryServices.ActiveDirectory;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;
using System.Runtime.Versioning;
using System.Security.Policy;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Xml.Linq;
using static PleasantvilleGame.EventViewerRandomMovement;
using Application = System.Windows.Application;
using Color = System.Windows.Media.Color;
using MessageBox = System.Windows.MessageBox;

namespace PleasantvilleGame
{
   //-------------------------------------------
   public abstract class GameState : IGameState
   {
      abstract public string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll); // abstract function...GameEngine calls PerformAction() 
      static public IGameState GetGameState(GamePhase phase) // static method that returns the next GameState object based on GamePhase
      {
         switch (phase)
         {
            case GamePhase.GameSetup: return new GameStateSetup();
            case GamePhase.AlienMovement: return new GameStateAlienPlayerMovement();
            case GamePhase.AlienTakeovers: return new GameStateAlienTakeover();
            case GamePhase.Combats: return new GameStateCombat();
            case GamePhase.Conversations: return new GameStateConversations();
            case GamePhase.ImplantRemovals: return new GameStateImplantRemoval();
            case GamePhase.Influences: return new GameStateInfluences();
            case GamePhase.Iterrogations: return new GameStateIterrogations();
            case GamePhase.RandomMovement: return new GameStateRandomMovement();
            case GamePhase.GameEnd: return new GameStateEnded();
            case GamePhase.TownspersonMovement: return new GameStateTownPlayerMovement();
            case GamePhase.UnitTest: return new GameStateUnitTest();
            default:
               Logger.Log(LogEnum.LE_ERROR, "GetGameState(): reached default phase=" + phase.ToString());
               return new GameStateEnded();
         }
      }
      protected void PrintDiagnosticInfoToLog()
      {
         StringBuilder sb = new StringBuilder();
         sb.Append("\n\tGameVersion=");
         Version? version = Assembly.GetExecutingAssembly().GetName().Version;
         if (null != version)
         {
            sb.Append(version.ToString());
            sb.Append("_");
            DateTime linkerTime = Utilities.GetBuildDate(Assembly.GetExecutingAssembly());
            sb.Append(linkerTime.ToString());
         }
         //--------------------------------------------
         Assembly assem = Assembly.GetExecutingAssembly();
         var attributes = assem.CustomAttributes;
         foreach (var attribute in attributes)
         {
            if (attribute.AttributeType == typeof(TargetFrameworkAttribute))
            {
               var arg = attribute.ConstructorArguments.FirstOrDefault();
               sb.Append("\n\tTargetFramework=");
               sb.Append(arg.Value);
               break;
            }
         }
         sb.Append("\n\tOsVersion=");
         sb.Append(Environment.OSVersion.Version.Build.ToString());
         sb.Append("\n\tOS Desc=");
         sb.Append(RuntimeInformation.OSDescription.ToString());
         sb.Append("\n\tOS Arch=");
         sb.Append(RuntimeInformation.OSArchitecture.ToString());
         sb.Append("\n\tProcessorArch=");
         sb.Append(RuntimeInformation.ProcessArchitecture.ToString());
         sb.Append("\n\tnetVersion=");
         sb.Append(Environment.Version.ToString());
         sb.Append("\n\tCultureInfo=");
         sb.Append(CultureInfo.CurrentCulture.ToString());
         //--------------------------------------------
         Screen? screen = Screen.PrimaryScreen;
         if (null != screen)
         {
            var dpi = screen.Bounds.Width / System.Windows.SystemParameters.PrimaryScreenWidth;
            sb.Append("\n\tDPI=(");
            sb.Append(dpi.ToString("000.0"));
         }
         sb.Append(")\n\tAppDir=");
         sb.Append(MainWindow.theAssemblyDirectory);
         Logger.Log(LogEnum.LE_GAME_INIT_VERSION, sb.ToString());
      }
      protected bool ResetDieResults(IGameInstance gi)
      {
         try
         {
            Logger.Log(LogEnum.LE_SHOW_ROLL_RESET, "Reset_DieResults(): resetting die rolls gi.DieResults.Count=" + gi.DieResults.Count.ToString());
            if (0 == gi.DieResults.Count)
            {
               Logger.Log(LogEnum.LE_ERROR, "Reset_DieResults(): count=0;");
               return false;
            }
            foreach (KeyValuePair<string, int[]> kvp in gi.DieResults)
            {
               for (int i = 0; i < 3; ++i)
                  kvp.Value[i] = Utilities.NO_RESULT;
            }
         }
         catch (Exception)
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset_DieResults(): reset rolls");
            return false;
         }
         return true;
      }
      protected bool ResetPhase(IGameInstance gi, GamePhase phase)
      {
         Logger.Log(LogEnum.LE_SHOW_RESET_PHASE, "Reset_Phase(): ++++++++++++++++++++++++++++++++++++++++++++++++++++++++++++ TURN#" + gi.GameTurn.ToString() + " PHASE=" + phase.ToString());
         GameLoadMgr loadMgr = new GameLoadMgr();
         if (false == loadMgr.SaveGame(gi, MainMenuViewer.RECOVER_FILENAME_PHASE))
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset_Phase(): loadMgr.SaveGame() return false");
            return false;
         }
         gi.GamePhase = phase;
         gi.DieRollAction = GameAction.DieRollActionNone;
         gi.IsAlienAckedRandomMovement = false;
         gi.NumTownGuessesForZebulonLocation = 0;
         gi.RandomMoves.Clear();
         gi.MapItemCombat.Clear();
         gi.Takeovers.Clear();
         Logger.Log(LogEnum.LE_SHOW_MIM_CLEAR, "Reset_Phase()");
         gi.MapItemMoves.Clear();
         gi.SelectedMapItems.Clear();
         gi.SelectedTerritories.Clear();
         if (false == ResetDieResults(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset_Phase(): Reset_DieResults() returned false");
            return false;
         }
         foreach (IStack stack in gi.Stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               mi.MovementUsed = 0;
               mi.Movement = mi.MovementOriginal;
               mi.IsMoved = false;
            }
         }
         return true;
      }
      protected bool LoadGame(ref IGameInstance gi)
      {
         foreach(IMapItemTakeover to in gi.Takeovers)
         {
            to.Alien.BackoutTakeover();
            to.Victim.BackoutTakeover();
            foreach (IMapItem observer in to.Observers)
               observer.BackoutTakeover();
         }
         return true;
      }
      protected void SetCommand(IGameInstance gi, GameAction action, GameAction drAction, string evt)
      {
         gi.GameCommands.Add(new GameCommand(gi.GamePhase, drAction, evt, action));
         gi.EventActive = gi.EventDisplayed = evt;
         gi.DieRollAction = drAction;
         if (10 < gi.GameCommands.Count) // remove oldest if over 10 commands
            gi.GameCommands.RemoveAt(0);
      }
      //------------
      protected bool RotateStack(IGameInstance gi)
      {
         if (null == gi.SelectedStack)
         {
            Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(Update_RotateStack): gi.SelectedStack=null");
            return false;
         }
         int count = gi.SelectedStack.MapItems.Count;
         if (count < 2)
            return true;
         IMapItem? bottom = gi.SelectedStack.MapItems[0];
         if (null == bottom)
         {
            Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(Update_RotateStack): bottom = null");
            return false;
         }
         for (int i = 1; i < count; i++)
            gi.SelectedStack.MapItems[i - 1] = gi.SelectedStack.MapItems[i];
         gi.SelectedStack.MapItems[count - 1] = bottom;
         count = 0;
         foreach (IMapItem mi in gi.SelectedStack.MapItems)
         {
            double offset = ((double)count * 3.0) + (mi.Zoom * Utilities.theMapItemOffset);
            mi.Location.X = gi.SelectedStack.Territory.CenterPoint.X - offset;
            mi.Location.Y = gi.SelectedStack.Territory.CenterPoint.Y - offset;
            ++count;
         }
         return true;
      }
      protected bool ScatterStack(IGameInstance gi)
      {
         if (null == gi.SelectedStack)
         {
            Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(Update_RotateStack): gi.SelectedStack=null");
            return false;
         }
         if (true == gi.SelectedStack.IsStacked)
         {
            gi.SelectedStack.IsStacked = false;
            foreach (IMapItem mi in gi.SelectedStack.MapItems)
               mi.Location = Territory.GetRandomPointBoundingRect(gi.SelectedStack.Territory, mi.Zoom * Utilities.theMapItemOffset);
         }
         else
         {
            gi.SelectedStack.IsStacked = true;
            double count = 0;
            foreach (IMapItem mi in gi.SelectedStack.MapItems)
            {
               double offset = (count * 3.0) + (mi.Zoom * Utilities.theMapItemOffset);
               mi.Location.X = gi.SelectedStack.Territory.CenterPoint.X - offset;
               mi.Location.Y = gi.SelectedStack.Territory.CenterPoint.Y - offset;
            }
         }
         return true;
      }
      protected bool ChooseRandomMovePeopleAndDest(IGameInstance gi)
      {
         if( 0 < gi.RandomMoves.Count ) // Loading existing game - need to reuse RandomMoves already saved off - cleared in ResetPhase() call
         {
            foreach (RandomMoveData rmd in gi.RandomMoves)
               Logger.Log(LogEnum.LE_SHOW_RANDOM_MOVE, "Choose_RandomMovePeopleAndDest(): loading name=" + rmd.myName + " moving to building=" + rmd.myBuildingName );
            return true;
         }
         const int numPeopleToMove = 4;
         int numPeopleMoved = 0;
         int loopCount = 200;
         while ((numPeopleMoved < numPeopleToMove) && (0 < loopCount--))
         {
            int die1 = Utilities.RandomGenerator.Next(5);
            int die2 = Utilities.RandomGenerator.Next(6);
            string name = TableMgr.GetTownspersonName(die1, die2); // die rolls expected to be 0 index based
            if ("ERROR" == name)
            {
               Logger.Log(LogEnum.LE_ERROR, "Choose_RandomMovePeopleAndDest(): TableMgr.GetTownspersonName() returned ERROR");
               return false;
            }
            die1 += 1;
            die2 += 1;
            //------------------------------------------------------------
            int die3 = Utilities.RandomGenerator.Next(5);
            int die4 = Utilities.RandomGenerator.Next(6);
            string fullBuildingName = TableMgr.GetTargetBuildingName(die3, die4); // die rolls expected to be 0 index based
            if ("ERROR" == fullBuildingName)
            {
               Logger.Log(LogEnum.LE_ERROR, "Choose_RandomMovePeopleAndDest(): GetTargetBuildingName() returned ERROR for d3=" + die3.ToString() + " d4=" + die4.ToString());
               return false;
            }
            die3 += 1;
            die4 += 1;
            Logger.Log(LogEnum.LE_SHOW_RANDOM_MOVE, "Choose_RandomMovePeopleAndDest(): moving " + name + " to " + fullBuildingName + " d1=" + die1.ToString() + " d2=" + die2.ToString() + " d3=" + die3.ToString() + " d4=" + die4.ToString());
            //------------------------------------------------------------
            bool isDuplicate = false;
            RandomMoveData randomMove = new RandomMoveData(name, fullBuildingName);
            foreach (RandomMoveData rmd in gi.RandomMoves)
            {
               if (rmd.myName == name)
               {
                  Logger.Log(LogEnum.LE_SHOW_RANDOM_MOVE, "Choose_RandomMovePeopleAndDest(): skipping name=" + name + " to building=" + fullBuildingName + " because it is in the RandomMovesData list");
                  isDuplicate = true; // duplicate still counts as a moved unit even though only moved once
                  break;
               }
            }
            bool isDead = false;
            foreach(IMapItem mi in gi.DeadPeople)
            {
               if (true == mi.Name.Contains(name))
                  isDead = true;
            }
            numPeopleMoved++; 
            if ( (false == isDuplicate) && (false == isDead) )
               gi.RandomMoves.Add(randomMove);
         }
         if (loopCount < 0)
         {
            Logger.Log(LogEnum.LE_SHOW_RANDOM_MOVE, "Choose_RandomMovePeopleAndDest(): invalid state loopCount=" + loopCount.ToString());
            return false;
         }
         return true;
      }
      protected bool CheckForTownMovement(IGameInstance gi, ref GameAction action)
      {
         gi.SelectedTerritories.Clear();
         bool isOverstack = false;
         foreach (Stack stack in gi.Stacks)
         {
            IMapItems controlledPeps = new MapItems();
            foreach (MapItem mi in stack.MapItems)
            {
               if ((true == mi.IsKilled) || (true == mi.IsTiedUp) || (true == mi.IsKnockedout) || (true == mi.IsStunned) || (mi.MovementUsed == mi.Movement))
                  continue;
               if (true == mi.IsControlled)
                  controlledPeps.Add(mi);
            }
            if( 0 < controlledPeps.Count )
               gi.SelectedTerritories.Add(stack.Territory);
            if (3 < controlledPeps.Count)
               isOverstack = true;
         }
         //--------------------------------------------------
         if( true == isOverstack)
            SetCommand(gi, action, GameAction.DieRollActionNone, "e008t1");
         else
            SetCommand(gi, action, GameAction.DieRollActionNone, "e008t");
         return true;
      }
      protected bool CheckForConversations(IGameInstance gi, ref GameAction action)
      {
         //------------------------------------------
         gi.SelectedMapItems.Clear();
         gi.SelectedTerritories.Clear();
         action = GameAction.Error;
         foreach (Stack stack in gi.Stacks)
         {
            IMapItems controlledPeps = new MapItems();
            IMapItems uncontrolledPeps = new MapItems();
            foreach (MapItem mi in stack.MapItems)
            {
               if ((true == mi.IsConversedThisTurn) || (true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsStunned) || (true == mi.IsTiedUp) || (true == mi.IsWary) || ("Zebulon" == mi.Name))
                  continue;
               if (true == mi.IsControlled)
                  controlledPeps.Add(mi);
               else if (false == mi.IsAlienKnown)
                  uncontrolledPeps.Add(mi);
            }
            if ((0 < controlledPeps.Count) && (0 < uncontrolledPeps.Count))
            {
               if (GamePhase.Conversations != gi.GamePhase)
               {
                  if (false == ResetPhase(gi, GamePhase.Conversations))
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CheckFor_Conversations(): Reset_Phase() returned error");
                     return false;
                  }
               }
               //---------------------------------------
               GameFeat changedFeat1;
               Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_Conversations():\n  Feats=" + GameEngine.theInGameFeats.ToString() + " \n SFeats=" + GameEngine.theStartingFeats.ToString());
               if (false == GameEngine.theInGameFeats.GetFeatChange(GameEngine.theStartingFeats, out changedFeat1)) // CheckFor_Conversations()
               {
                  Logger.Log(LogEnum.LE_ERROR, "CheckFor_Conversations(): GameEngine.theInGameFeats.GetFeat_Change() returned false");
                  return false;
               }
               if (false == String.IsNullOrEmpty(changedFeat1.Key))
               {
                  Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_Conversations(): Change=" + changedFeat1.ToString());
                  action = GameAction.UpdateShowFeat;
                  SetCommand(gi, action, GameAction.DieRollActionNone, "e503a");
                  return true;
               }
               //---------------------------------------
               Logger.Log(LogEnum.LE_SHOW_CONVERSATIONS, "CheckFor_Conversations(): adding stack=" + stack.ToString());
               gi.SelectedTerritories.Add(stack.Territory);
               action = GameAction.ConversationsSelect;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e009t");
            }
         }
         if (GameAction.ConversationsSelect == action)
            return true;
         //--------------------------------------------------
         if (false == CheckForInfluences(gi, ref action))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_Conversations(): CheckFor_Influence() returned error");
            return false;
         }
         return true;
      }
      protected bool CheckForInfluences(IGameInstance gi, ref GameAction action)
      {
         gi.SelectedMapItems.Clear();
         gi.SelectedTerritories.Clear();
         action = GameAction.Error;
         foreach (Stack stack in gi.Stacks)
         {
            IMapItems controlledPeps = new MapItems();
            IMapItems uncontrolledPeps = new MapItems();
            foreach (MapItem mi in stack.MapItems)
            {
               if ((true == mi.IsInfluencedThisTurn) || (true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsStunned) || (true == mi.IsTiedUp) || ("Zebulon" == mi.Name))
                  continue;
               if (true == mi.IsControlled)
                  controlledPeps.Add(mi);
               else if (false == mi.IsAlienKnown)
                  uncontrolledPeps.Add(mi);
            }
            if ((0 < controlledPeps.Count) && (0 < uncontrolledPeps.Count))
            {
               if (GamePhase.Influences != gi.GamePhase)
               {
                  if (false == ResetPhase(gi, GamePhase.Influences))
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CheckFor_Influences(): Reset_Phase() returned error");
                     return false;
                  }
               }
               //---------------------------------------
               GameFeat changedFeat1;
               Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_Influences():\n  Feats=" + GameEngine.theInGameFeats.ToString() + " \n SFeats=" + GameEngine.theStartingFeats.ToString());
               if (false == GameEngine.theInGameFeats.GetFeatChange(GameEngine.theStartingFeats, out changedFeat1)) // CheckFor_Conversations()
               {
                  Logger.Log(LogEnum.LE_ERROR, "CheckFor_Influences(): GameEngine.theInGameFeats.GetFeat_Change() returned false");
                  return false;
               }
               if (false == String.IsNullOrEmpty(changedFeat1.Key))
               {
                  Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_Influences(): Change=" + changedFeat1.ToString());
                  action = GameAction.UpdateShowFeat;
                  SetCommand(gi, action, GameAction.DieRollActionNone, "e503a");
                  return true;
               }
               //---------------------------------------
               Logger.Log(LogEnum.LE_SHOW_INFLUENCES, "CheckFor_Influences(): adding stack=" + stack.ToString());
               gi.SelectedTerritories.Add(stack.Territory);
               action = GameAction.InfluencesSelect;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e010t");
            }
         }
         if (GameAction.InfluencesSelect == action)
            return true;
         //--------------------------------------------------
         if (false == CheckForCombats(gi, ref action))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_Influences(): Reset_Phase() returned error");
            return false;
         }
         return true;
      }
      protected bool CheckForCombats(IGameInstance gi, ref GameAction action)
      {
         gi.SelectedMapItems.Clear();
         gi.SelectedTerritories.Clear();
         action = GameAction.Error;
         foreach (Stack stack in gi.Stacks)
         {
            IMapItems controlledPeps = new MapItems();
            IMapItems uncontrolledPeps = new MapItems();
            IMapItems knownAliens = new MapItems();
            IMapItems unknownAliens = new MapItems();
            foreach (MapItem mi in stack.MapItems)
            {
               if ((true == mi.IsCombatThisTurn) || (true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsStunned) || (true == mi.IsTiedUp) || (("Zebulon" == mi.Name) && (false==mi.IsAlienKnown)) )
                  continue;
               if (true == mi.IsControlled)
                  controlledPeps.Add(mi);
               else if (true == mi.IsAlienKnown)
                  knownAliens.Add(mi);
               else if (true == mi.IsAlienUnknown)
                  unknownAliens.Add(mi);
               else
                  uncontrolledPeps.Add(mi); 
            }
            if ((0 < controlledPeps.Count) && ((0 < uncontrolledPeps.Count) || (0 < knownAliens.Count) || (0 < unknownAliens.Count)))
            {
               if (GamePhase.Combats != gi.GamePhase)
               {
                  if (false == ResetPhase(gi, GamePhase.Combats))
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CheckFor_Combats(): Reset_Phase() returned error");
                     return false;
                  }
               }
               //---------------------------------------
               GameFeat changedFeat1;
               Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_Combats():\n  Feats=" + GameEngine.theInGameFeats.ToString() + " \n SFeats=" + GameEngine.theStartingFeats.ToString());
               if (false == GameEngine.theInGameFeats.GetFeatChange(GameEngine.theStartingFeats, out changedFeat1)) // CheckFor_Combats()
               {
                  Logger.Log(LogEnum.LE_ERROR, "CheckFor_Combats(): GameEngine.theInGameFeats.GetFeat_Change() returned false");
                  return false;
               }
               if (false == String.IsNullOrEmpty(changedFeat1.Key))
               {
                  Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_Combats(): Change=" + changedFeat1.ToString());
                  action = GameAction.UpdateShowFeat;
                  SetCommand(gi, action, GameAction.DieRollActionNone, "e503a");
                  return true;
               }
               //---------------------------------------
               Logger.Log(LogEnum.LE_SHOW_COMBATS, "CheckFor_Combats(): Adding t=" + stack.Territory.ToString() + " c=" + controlledPeps.Count.ToString() + " u=" + uncontrolledPeps.Count.ToString() + " ka=" + knownAliens.Count.ToString() + " ua=" + unknownAliens.Count.ToString());
               gi.SelectedTerritories.Add(stack.Territory);
               action = GameAction.CombatsSelect;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e011t");
            }
         }
         if (GameAction.CombatsSelect == action)
            return true;
         CompleteCombatPhase(gi);
         if (false == CheckForIterogations(gi, ref action))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_Combats(): CheckFor_Iterogations() returned error");
            return false;
         }
         return true;
      }
      protected void CompleteCombatPhase(IGameInstance gi)
      {
         foreach (Stack stack in gi.Stacks) 
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if ((true == mi.IsStunned) && (false == mi.IsStunnedThisTurn) ) // Unstunned - For each person who was stunned returns to the game
               {
                  mi.IsStunned = false;
               }
               if ((true == mi.IsKnockedout) && (false == mi.IsKnockedoutThisTurn) )
               {
                  mi.IsKnockedout = false;
                  if ((true == mi.IsControlled) || (true == mi.IsUncontrolled())) // alien counters do not become stunned
                     mi.IsStunned = true;
               }
            }
         }
      }
      protected bool CheckForIterogations(IGameInstance gi, ref GameAction action)
      {
         gi.SelectedMapItems.Clear();
         gi.SelectedTerritories.Clear();
         if (false == gi.Zebulon.IsAlienKnown)  // If Zebulon is already on the map board, no need to iterogate
         {
            foreach (Stack stack in gi.Stacks)
            {
               if (stack.MapItems.Count < 2)
                  continue;
               IMapItems controlled = new MapItems();
               IMapItems surrenderedAliens = new MapItems();
               foreach (MapItem mi in stack.MapItems)
               {
                  if ((true == mi.IsInterrogated) || (true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsStunned))
                     continue;
                  if (true == mi.IsControlled)
                  {
                     controlled.Add(mi);
                  }
                  else
                  {
                     if ((true == mi.IsAlienKnown) && ((true == mi.IsSurrendered) || (true == mi.IsTiedUp)))
                     {
                        surrenderedAliens.Add(mi);
                     }
                  }
               }
               if (((0 < controlled.Count) && (0 < surrenderedAliens.Count)))
               {
                  if (GamePhase.Iterrogations != gi.GamePhase)
                  {
                     if (false == ResetPhase(gi, GamePhase.Iterrogations))
                     {
                        Logger.Log(LogEnum.LE_ERROR, "CheckFor_Iterogations(): Reset_Phase() returned error");
                        return false;
                     }

                  }
                  //---------------------------------------
                  GameFeat changedFeat1;
                  Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_Iterogations():\n  Feats=" + GameEngine.theInGameFeats.ToString() + " \n SFeats=" + GameEngine.theStartingFeats.ToString());
                  if (false == GameEngine.theInGameFeats.GetFeatChange(GameEngine.theStartingFeats, out changedFeat1)) // CheckFor_Iterogations()
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CheckFor_Iterogations(): GameEngine.theInGameFeats.GetFeat_Change() returned false");
                     return false;
                  }
                  if (false == String.IsNullOrEmpty(changedFeat1.Key))
                  {
                     Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_Iterogations(): Change=" + changedFeat1.ToString());
                     action = GameAction.UpdateShowFeat;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e503a");
                     return true;
                  }
                  //---------------------------------------
                  Logger.Log(LogEnum.LE_SHOW_ITEROGATIONS, "CheckFor_Iterogations(): adding stack=" + stack.ToString());
                  gi.SelectedTerritories.Add(stack.Territory);
                  action = GameAction.InterrogationsSelect;
                  SetCommand(gi, action, GameAction.DieRollActionNone, "e012t");
               }
            }
            if (GameAction.InterrogationsSelect == action)
               return true;
         }
         if (false == CheckForImplantRemovals(gi, ref action))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_Iterogations(): CheckFor_ImplantRemovals() returned error");
            return false;
         }
         return true;
      }
      protected bool CheckForImplantRemovals(IGameInstance gi, ref GameAction action)
      {
         gi.SelectedMapItems.Clear();
         gi.SelectedTerritories.Clear();
         foreach (Stack stack in gi.Stacks)
         {
            if (stack.MapItems.Count < 2)
               continue;
            IMapItems controlled = new MapItems();
            IMapItems aliens = new MapItems();
            foreach (MapItem mi in stack.MapItems)
            {
               if ((true == mi.IsImplantRemovalAttempt) || (true == mi.IsImplantRemovalAttemptThisTurn) || (true == mi.IsKilled))
                  continue;
               if ((true == mi.IsControlled) && (false == mi.IsKnockedout) && (false == mi.IsTiedUp) && (false == mi.IsStunned))
                  controlled.Add(mi);
               else if ((true == mi.IsAlienKnown) && ((true == mi.IsTiedUp) || (true == mi.IsSurrendered) || (true == mi.IsKnockedout)))
                  aliens.Add(mi);
            }
            if ( (0 < controlled.Count) && (0 < aliens.Count) )
            {
               if (GamePhase.ImplantRemovals != gi.GamePhase)
               {
                  if (false == ResetPhase(gi, GamePhase.ImplantRemovals))
                  {
                     Logger.Log(LogEnum.LE_ERROR, "CheckFor_ImplantRemovals(): Reset_Phase() returned error");
                     return false;
                  }
               }
               //---------------------------------------
               GameFeat changedFeat1;
               Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_ImplantRemovals():\n  Feats=" + GameEngine.theInGameFeats.ToString() + " \n SFeats=" + GameEngine.theStartingFeats.ToString());
               if (false == GameEngine.theInGameFeats.GetFeatChange(GameEngine.theStartingFeats, out changedFeat1)) // CheckFor_ImplantRemovals()
               {
                  Logger.Log(LogEnum.LE_ERROR, "CheckFor_ImplantRemovals(): GameEngine.theInGameFeats.GetFeat_Change() returned false");
                  return false;
               }
               if (false == String.IsNullOrEmpty(changedFeat1.Key))
               {
                  Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_ImplantRemovals(): Change=" + changedFeat1.ToString());
                  action = GameAction.UpdateShowFeat;
                  SetCommand(gi, action, GameAction.DieRollActionNone, "e503a");
                  return true;
               }
               //---------------------------------------
               Logger.Log(LogEnum.LE_SHOW_REMOVALS, "CheckFor_ImplantRemovals(): adding stack=" + stack.ToString() + " controlled=" + controlled.ToString());
               gi.SelectedTerritories.Add(stack.Territory);
               action = GameAction.ImplantRemovalsSelect;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e013t");
            }
         }
         if (GameAction.ImplantRemovalsSelect == action)
            return true;
         if (false == CheckForAlienTakeovers(gi, ref action))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_ImplantRemovals(): CheckFor_AlienTakeovers() returned error");
            return false;
         }
         return true;
      }
      protected bool CheckForAlienTakeovers(IGameInstance gi, ref GameAction action)
      {
         if (false == ResetPhase(gi, GamePhase.AlienTakeovers))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_AlienTakeovers(): Reset_Phase() returned error");
            return false;
         }
         action = GameAction.AlienTakeoversShow;
         if (false == gi.PlayerAlien.ShowPossibleTakeover(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_AlienTakeovers(): Perform_AlienTakeover() returned error");
            return false;
         }
         if( 0 <  gi.SelectedTerritories.Count)
         {
            SetCommand(gi, GameAction.AlienTakeoversShow, GameAction.DieRollActionNone, gi.EventActive);
         }
         else
         {
            if (false == CheckForEndOfGame(gi, ref action)) // CheckFor_AlienTakeovers() - no alien takeover places
            {
               Logger.Log(LogEnum.LE_ERROR, "CheckFor_AlienTakeovers(): CheckFor_EndOfGame() returned error");
               return false;
            }
         }
         return true;
      }
      protected bool CheckForEndOfGame(IGameInstance gi, ref GameAction action)
      {
         GameLoadMgr loadMgr = new GameLoadMgr();
         if (false == loadMgr.SaveGame(gi, MainMenuViewer.RECOVER_FILENAME_PHASE)) // Save off results of the Alien Takeover phase
         {
            Logger.Log(LogEnum.LE_ERROR, "Check_ForEndOfGame(): loadMgr.SaveGame() return false");
            return false;
         }
         //-----------------------------------------------------------
         int uncontrolledInfluence = 0;
         int controlledInfluence = 0;
         int knownAlienInfluence = 0;
         int unknownAlienInfluence = 0;
         foreach (IStack stack1 in gi.Stacks)
         {
            foreach (MapItem mi in stack1.MapItems)
            {
               if ((true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsStunned) || (true == mi.IsTiedUp))
                  continue;
               else if (true == mi.IsControlled)
                  controlledInfluence += mi.Influence;
               else if (true == mi.IsAlienKnown)
                  knownAlienInfluence += mi.Influence;
               else if (true == mi.IsAlienUnknown)
                  unknownAlienInfluence += mi.Influence;
               else
                  uncontrolledInfluence += mi.Influence;
            }
         }
         int totalInfluence = uncontrolledInfluence + knownAlienInfluence + unknownAlienInfluence + controlledInfluence;
         int alienInfluenceTotal = unknownAlienInfluence + knownAlienInfluence;
         Logger.Log(LogEnum.LE_GAME_END_CHECK, "Check_ForEndOfGame(): z=" + gi.Zebulon.ToString() + " (uc=" + uncontrolledInfluence.ToString() + ") + (k=" + knownAlienInfluence.ToString() + ") + (uk=" + unknownAlienInfluence.ToString() + ") + (tp=" + controlledInfluence.ToString() + ") = (tot=" + totalInfluence.ToString() + ")");
         gi.Statistics.SetValue("NumTownInfluence", controlledInfluence);
         gi.Statistics.SetValue("NumAlienInfluence", alienInfluenceTotal);
         //-----------------------------------------------------------
         Option optionTownSolo = gi.Options.Find("TownSolo");
         Option optionAlienSolo = gi.Options.Find("AlienSolo");
         Option optionTownHost = gi.Options.Find("TownHost");
         Option optionAlienClient = gi.Options.Find("AlienClient");
         if ( true == gi.Zebulon.IsKilled )
         {
            gi.Statistics.AddOne("NumTownWin"); // CheckFor_EndOfGame() - Zebulon Killed - Town won in combat
            Logger.Log(LogEnum.LE_GAME_END, "CheckFor_EndOfGame(): Zebulon is KIA");
            gi.EndGameReason = "Zebulon is defeated";
            gi.GamePhase = GamePhase.GameEnd;
            if (true == optionTownSolo.IsEnabled )
            {
               action = GameAction.EndGameWin;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
               GameEngine.theInGameFeats.AddOne("EndTownSoloWinKillZebulon");
               gi.Statistics.AddOne("NumWins");
               GameStatistic stat = gi.Statistics.Find("MaxTownInfluenceAtGameEnd");
               if (stat.Value < controlledInfluence)
                  stat.Value = controlledInfluence;
               GameStatistic stat1 = gi.Statistics.Find("MinTownInfluenceAtGameEnd");
               if ((0 == stat1.Value) || (controlledInfluence < stat1.Value))
                  stat1.Value = controlledInfluence;
            }
            else if (true == optionTownHost.IsEnabled)
            {
               action = GameAction.EndGameWin;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
               GameEngine.theInGameFeats.AddOne("EndTownHostWinKillZebulon");
               gi.Statistics.AddOne("NumWins");
               GameStatistic stat = gi.Statistics.Find("MaxTownInfluenceAtGameEnd");
               if (stat.Value < controlledInfluence)
                  stat.Value = controlledInfluence;
               GameStatistic stat1 = gi.Statistics.Find("MinTownInfluenceAtGameEnd");
               if ((0 == stat1.Value) || (controlledInfluence < stat1.Value))
                  stat1.Value = controlledInfluence;
            }
            else if ( (true == optionAlienSolo.IsEnabled) || (true == optionAlienClient.IsEnabled) )
            {
               action = GameAction.EndGameLose;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
            }
            return true;
         }
         IMapItems killedMapItems = new MapItems();
         foreach (Stack stack in gi.Stacks) //  Tied Up MapItems - Tied up players are freed if a friendly counter is in the same hex at the end of the turn.
         {
            IMapItems alienTiedUpPersons = new MapItems();
            IMapItems controlledTiedUpPersons = new MapItems();
            bool isFriendlyAlienHelping = false;
            bool isFriendlyControlledHelping = false;
            foreach (MapItem mi in stack.MapItems)
            {
               mi.MovementUsed = 0;
               mi.Movement = mi.MovementOriginal;
               mi.IsMoved = false;
               //-----------------------------
               mi.IsMoveStoppedThisTurn = false;
               mi.IsMoveAllowedToResetThisTurn = true;
               mi.IsConversedThisTurn = false;
               mi.IsInfluencedThisTurn = false;
               mi.IsMovingThisTurn = false;  // CheckForEndOfGame()
               mi.IsCombatThisTurn = false;
               mi.IsKnockedoutThisTurn = false;
               mi.IsStunnedThisTurn = false;
               mi.IsImplantRemovalAttemptThisTurn = false;
               mi.IsObserveThisTurn = false;
               mi.IsTakenOverThisTurn = false;
               mi.IsSkepticalWhenTurningWaryThisTurn = false;
               if (true == mi.IsKilled)
               {
                  mi.IsTiedUp = false;
                  mi.IsKnockedout = false;
                  mi.IsStunned = false;
                  mi.IsWary = false;
                  mi.IsSkeptical = false;
                  killedMapItems.Add(mi);
                  continue;
               }
               if (true == mi.IsSurrendered)
                  continue;
               if (true == mi.IsTiedUp) // Cound be stunned or unconscious
               {
                  if (true == mi.IsAlienKnown)
                  {
                     alienTiedUpPersons.Add(mi);
                     Logger.Log(LogEnum.LE_GAMESTATE_TIED_UP, "CheckFor_EndOfGame(): adding to alienTiedUpPersons mi=" + mi.ToString() + " in t=" + stack.Territory.ToString());
                  }
                  else if (true == mi.IsControlled)
                  {
                     controlledTiedUpPersons.Add(mi);
                     Logger.Log(LogEnum.LE_GAMESTATE_TIED_UP, "CheckFor_EndOfGame(): adding to controlledTiedUpPersons mi=" + mi.ToString() + " in t=" + stack.Territory.ToString());
                  }
               }
               if ((false == mi.IsTiedUp) && (false == mi.IsKnockedout) && (false == mi.IsStunned))
               {
                  if (true == mi.IsAlienKnown)
                  {
                     isFriendlyAlienHelping = true;
                     Logger.Log(LogEnum.LE_GAMESTATE_TIED_UP, "CheckFor_EndOfGame(): isFriendlyAlienHelping=true due to mi=" + mi.ToString());
                  }
                  else if (true == mi.IsControlled)
                  {
                     isFriendlyControlledHelping = true;
                     Logger.Log(LogEnum.LE_GAMESTATE_TIED_UP, "CheckFor_EndOfGame(): isFriendlyControlledHelping=true due to mi=" + mi.ToString());
                  }
               }
            }
            if (true == isFriendlyAlienHelping)
            {
               foreach (IMapItem alien in alienTiedUpPersons) // known aliens tied up
               {
                  alien.IsTiedUp = false;
                  alien.IsSurrendered = false;
                  Logger.Log(LogEnum.LE_GAMESTATE_TIED_UP, "CheckFor_EndOfGame(): untieing alien=" + alien.ToString());
               }
            }
            if (true == isFriendlyControlledHelping)
            {
               foreach (IMapItem controlled in controlledTiedUpPersons)
               {
                  controlled.IsTiedUp = false;
                  Logger.Log(LogEnum.LE_GAMESTATE_TIED_UP, "CheckFor_EndOfGame(): untieing controlled=" + controlled.ToString());
               }
            }
         }
         //-----------------------------------------------------------
         gi.DieRollAction = GameAction.DieRollActionNone;
         gi.IsAlienAckedRandomMovement = false;
         gi.NumTownGuessesForZebulonLocation = 0;
         gi.RandomMoves.Clear();
         gi.MapItemCombat.Clear();
         gi.Takeovers.Clear();
         Logger.Log(LogEnum.LE_SHOW_MIM_CLEAR, "Reset_Phase()");
         gi.MapItemMoves.Clear();
         gi.SelectedMapItems.Clear();
         gi.SelectedTerritories.Clear();
         if (false == ResetDieResults(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "Reset_Phase(): Reset_DieResults() returned false");
            return false;
         }
         //-----------------------------------------------------------
         foreach (IMapItem mi in killedMapItems)
         {
            gi.Stacks.Remove(mi);
            gi.DeadPeople.Add(mi);
            mi.Location = Territory.GetRandomPointBoundingRect(mi.TerritoryCurrent, 30);
         }
         //-----------------------------------------------------------
         if (false == CheckForInfluenceError(gi)) // check for any errors
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_EndOfGame(): CheckFor_InfluenceError() returned error");
            return false;
         }
         if (alienInfluenceTotal <= 0)   // If the Alien controlled influcence reaches zero, game over
         {
            Logger.Log(LogEnum.LE_GAME_END, "Check_ForEndOfGame(): Alien Player eliminated uk=" + unknownAlienInfluence.ToString() + " k=" + knownAlienInfluence.ToString());
            gi.EndGameReason = "Alien Player Eliminated";
            gi.GamePhase = GamePhase.GameEnd;
            if (true == optionTownSolo.IsEnabled)
            {
               GameEngine.theInGameFeats.AddOne("EndTownSoloWinAlienEliminated");
               gi.Statistics.AddOne("NumWins");
               action = GameAction.EndGameWin;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
               GameStatistic stat = gi.Statistics.Find("MaxTownInfluenceAtGameEnd");
               if (stat.Value < controlledInfluence)
                  stat.Value = controlledInfluence;
               GameStatistic stat1 = gi.Statistics.Find("MinTownInfluenceAtGameEnd");
               if ((0 == stat1.Value) || (controlledInfluence < stat1.Value))
                  stat1.Value = controlledInfluence;
            }
            else if (true == optionTownHost.IsEnabled)
            {
               GameEngine.theInGameFeats.AddOne("EndTownHostWinAlienEliminated");
               gi.Statistics.AddOne("NumWins");
               action = GameAction.EndGameWin;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
               GameStatistic stat = gi.Statistics.Find("MaxTownInfluenceAtGameEnd");
               if (stat.Value < controlledInfluence)
                  stat.Value = controlledInfluence;
               GameStatistic stat1 = gi.Statistics.Find("MinTownInfluenceAtGameEnd");
               if ((0 == stat1.Value) || (controlledInfluence < stat1.Value))
                  stat1.Value = controlledInfluence;
            }
            else if (true == optionAlienSolo.IsEnabled)
            {
               action = GameAction.EndGameLose;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
            }
            else if (true == optionAlienClient.IsEnabled)
            {
               action = GameAction.EndGameLose;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
            }
         }
         else if (controlledInfluence <= 0)  // If the Towns controlled influcence reaches zero, game over
         {
            Logger.Log(LogEnum.LE_GAME_END, "Check_ForEndOfGame(): Town player is eliminated influence=" + controlledInfluence.ToString());
            gi.EndGameReason = "Town Player Eliminated";
            gi.GamePhase = GamePhase.GameEnd;
            if (true == optionTownSolo.IsEnabled)
            {
               action = GameAction.EndGameLose;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
            }
            else if (true == optionTownHost.IsEnabled)
            {
               action = GameAction.EndGameLose;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
            }
            else if (true == optionAlienSolo.IsEnabled)
            {
               GameEngine.theInGameFeats.AddOne("EndAlienSoloWinTownEliminated");
               gi.Statistics.AddOne("NumWins");
               action = GameAction.EndGameWin;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
               GameStatistic stat = gi.Statistics.Find("MaxTownInfluenceAtGameEnd");
               if (stat.Value < controlledInfluence)
                  stat.Value = controlledInfluence;
               GameStatistic stat1 = gi.Statistics.Find("MinTownInfluenceAtGameEnd");
               if ((0 == stat1.Value) || (controlledInfluence < stat1.Value))
                  stat1.Value = controlledInfluence;
            }
            else if (true == optionAlienClient.IsEnabled)
            {
               GameEngine.theInGameFeats.AddOne("EndAlienClientWinTownEliminated");
               gi.Statistics.AddOne("NumWins");
               action = GameAction.EndGameWin;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
               GameStatistic stat = gi.Statistics.Find("MaxTownInfluenceAtGameEnd");
               if (stat.Value < controlledInfluence)
                  stat.Value = controlledInfluence;
               GameStatistic stat1 = gi.Statistics.Find("MinTownInfluenceAtGameEnd");
               if ((0 == stat1.Value) || (controlledInfluence<stat1.Value) )
                  stat1.Value = controlledInfluence;
            }
         }
         else
         {
            if (11 < gi.GameTurn) // Determine turn number.  If reach 12, game is over.
            {
               int halfInfluence = (int)((double)totalInfluence * 0.5);
               Logger.Log(LogEnum.LE_GAME_END, "Check_ForEndOfGame(): Turn=" + gi.GameTurn + " tot=" + totalInfluence.ToString() + " half=" + halfInfluence.ToString() + " tp=" + controlledInfluence.ToString() + " a=" + alienInfluenceTotal.ToString());
               gi.EndGameReason = "Last Turn";
               gi.GamePhase = GamePhase.GameEnd;
               if (halfInfluence <= controlledInfluence)
               {
                  if (true == optionTownSolo.IsEnabled)
                  {
                     GameEngine.theInGameFeats.AddOne("EndTownSoloWinOnInfluence");
                     gi.Statistics.AddOne("NumWins");
                     action = GameAction.EndGameWin;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
                     GameStatistic stat = gi.Statistics.Find("MaxTownInfluenceAtGameEnd");
                     if (stat.Value < controlledInfluence)
                        stat.Value = controlledInfluence;
                     GameStatistic stat1 = gi.Statistics.Find("MinTownInfluenceAtGameEnd");
                     if ((0 == stat1.Value) || (controlledInfluence < stat1.Value))
                        stat1.Value = controlledInfluence;
                  }
                  else if (true == optionTownHost.IsEnabled)
                  {
                     GameEngine.theInGameFeats.AddOne("EndTownHostWinOnInfluence");
                     gi.Statistics.AddOne("NumWins");
                     action = GameAction.EndGameWin;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
                     GameStatistic stat = gi.Statistics.Find("MaxTownInfluenceAtGameEnd");
                     if (stat.Value < controlledInfluence)
                        stat.Value = controlledInfluence;
                     GameStatistic stat1 = gi.Statistics.Find("MinTownInfluenceAtGameEnd");
                     if ((0 == stat1.Value) || (controlledInfluence < stat1.Value))
                        stat1.Value = controlledInfluence;
                  }
                  else if (true == optionAlienSolo.IsEnabled)
                  {
                     action = GameAction.EndGameLose;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
                  }
                  else if (true == optionAlienClient.IsEnabled)
                  {
                     action = GameAction.EndGameLose;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
                  }
               }
               else
               {
                  if (true == optionTownSolo.IsEnabled)
                  {
                     action = GameAction.EndGameLose;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
                  }
                  else if (true == optionTownHost.IsEnabled)
                  {
                     action = GameAction.EndGameLose;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e502");
                  }
                  else if (true == optionAlienSolo.IsEnabled)
                  {
                     GameEngine.theInGameFeats.AddOne("EndAlienSoloWinOnInfluence");
                     gi.Statistics.AddOne("NumWins");
                     action = GameAction.EndGameWin;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
                     GameStatistic stat = gi.Statistics.Find("MaxAlienInfluenceAtGameEnd");
                     if (stat.Value < alienInfluenceTotal)
                        stat.Value = alienInfluenceTotal;
                     GameStatistic stat1 = gi.Statistics.Find("MinAlienInfluenceAtGameEnd");
                     if ((0 == stat1.Value) || (alienInfluenceTotal < stat1.Value))
                        stat1.Value = alienInfluenceTotal;
                  }
                  else if (true == optionAlienClient.IsEnabled)
                  {
                     GameEngine.theInGameFeats.AddOne("EndAlienClientWinOnInfluence");
                     gi.Statistics.AddOne("NumWins");
                     action = GameAction.EndGameWin;
                     SetCommand(gi, action, GameAction.DieRollActionNone, "e501");
                     GameStatistic stat = gi.Statistics.Find("MaxAlienInfluenceAtGameEnd");
                     if (stat.Value < alienInfluenceTotal)
                        stat.Value = alienInfluenceTotal;
                     GameStatistic stat1 = gi.Statistics.Find("MinAlienInfluenceAtGameEnd");
                     if ((0 == stat1.Value) || (alienInfluenceTotal < stat1.Value))
                        stat1.Value = alienInfluenceTotal;
                  }
               }
            }
         }
         //-----------------------------------------------------------
         if ((GameAction.EndGameWin != action) && (GameAction.EndGameLose != action))
         {
            if ( false == StartNewTurn(gi, ref action))
            {
               Logger.Log(LogEnum.LE_ERROR, "CheckFor_EndOfGame(): Start_NewTurn() returned false");
               return false;
            }
            if (false == loadMgr.SaveGame(gi, MainMenuViewer.RECOVER_FILENAME_TURN))
            {
               Logger.Log(LogEnum.LE_ERROR, "CheckFor_EndOfGame(): loadMgr.SaveGame() return false");
               return false;
            }
         }
         return true;
      }
      protected bool StartNewTurn(IGameInstance gi, ref GameAction action)
      {
         gi.GameTurn++;
         gi.GamePhase = GamePhase.RandomMovement;
         Logger.Log(LogEnum.LE_SHOW_RESET_PHASE, "StartNewTurn(): ============================================================================================================================== TURN#" + gi.GameTurn.ToString() );
         //---------------------------------------
         GameFeat changedFeat1;
         Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "CheckFor_EndOfGame():\n  Feats=" + GameEngine.theInGameFeats.ToString() + " \n SFeats=" + GameEngine.theStartingFeats.ToString());
         if (false == GameEngine.theInGameFeats.GetFeatChange(GameEngine.theStartingFeats, out changedFeat1)) // CheckFor_EndOfGame()
         {
            Logger.Log(LogEnum.LE_ERROR, "Start_NewTurn(): GameEngine.theInGameFeats.GetFeat_Change() returned false");
            return false;
         }
         if (false == String.IsNullOrEmpty(changedFeat1.Key))
         {
            Logger.Log(LogEnum.LE_VIEW_SHOW_FEATS, "Start_NewTurn(): Change=" + changedFeat1.ToString());
            action = GameAction.UpdateShowFeat;
            SetCommand(gi, action, GameAction.DieRollActionNone, "e503a");
            return true;
         }
         if (false == ChooseRandomMovePeopleAndDest(gi)) // setup for next Random Move Phase
         {
            Logger.Log(LogEnum.LE_ERROR, "Start_NewTurn(): Create_RandomMoves() returned false");
            return false;
         }
         //---------------------------------------
         action = GameAction.RandomMovementStartTowns;
         SetCommand(gi, action, GameAction.DieRollActionNone, "e005");
         return true;
      }
      protected bool CheckForInfluenceError(IGameInstance gi)
      {
         int totalInfluence = 0;
         int cogentInfluence = 0;
         int knownInfluence = 0;
         int unknownInfluence = 0;
         int controlledInfluence = 0;
         int uncontrolledInfluence = 0;
         int incapacitatedInfluence = 0;
         int tiedUpInfluence = 0;
         int stunnedInfluence = 0;
         int unconsciousInfluence = 0;
         int surrenderedInfluence = 0;
         int killedInfluence = 0;
         int errorInfluence = 0;
         foreach(IStack stack in gi.Stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               totalInfluence += mi.Influence;
               if ((false == mi.IsTiedUp) && (false == mi.IsKnockedout) && (false == mi.IsStunned) && (false == mi.IsSurrendered) && (false == mi.IsKilled))
               {
                  cogentInfluence += mi.Influence;
                  if (true == mi.IsControlled)
                     controlledInfluence += mi.Influence;
                  if (true == mi.IsAlienKnown)
                     knownInfluence += mi.Influence;
                  if (true == mi.IsAlienUnknown)
                     unknownInfluence += mi.Influence;
                  if ((false == mi.IsControlled) && (false == mi.IsAlienKnown) && (false == mi.IsAlienUnknown))
                     uncontrolledInfluence += mi.Influence;
               }
               else
               {
                  incapacitatedInfluence += mi.Influence;
                  if (true == mi.IsKilled)
                     killedInfluence += mi.Influence;
                  else if (true == mi.IsSurrendered)
                     surrenderedInfluence += mi.Influence;
                  else if (true == mi.IsKnockedout)
                     unconsciousInfluence += mi.Influence;
                  else if (true == mi.IsStunned)
                     stunnedInfluence += mi.Influence;
                  else if (true == mi.IsTiedUp)
                     tiedUpInfluence += mi.Influence;
                  else
                     errorInfluence += mi.Influence;
               }
            }
         }
         foreach(IMapItem mi in gi.DeadPeople)
         {
            incapacitatedInfluence += mi.Influence;
            totalInfluence += mi.Influence;
         }
         //--------------------------------------------------------
         if (337 != totalInfluence)
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_InfluenceError(): 337 != (total=" + totalInfluence.ToString() + ")");
            return false;
         }
         if (totalInfluence != (cogentInfluence + incapacitatedInfluence))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_InfluenceError(): (t=" + totalInfluence.ToString() + ") != (cog=" + cogentInfluence.ToString() + " ) + " + "(inc=" + incapacitatedInfluence.ToString()+")");
            return false;
         }
         if ( (cogentInfluence != (controlledInfluence + knownInfluence + unknownInfluence + uncontrolledInfluence)))
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_InfluenceError(): (cog=" + cogentInfluence.ToString() + ") != (c=" + controlledInfluence.ToString() + ") + " + "(k=" + knownInfluence.ToString() + ") " + "(uk=" + unknownInfluence.ToString() + ") " + "(uc=" + uncontrolledInfluence.ToString() + ")");
            return false;
         }
         if (0 != errorInfluence)
         {
            Logger.Log(LogEnum.LE_ERROR, "CheckFor_InfluenceError(): 0 != (e=" + errorInfluence.ToString() + ")");
            return false;
         }
         return true;
      }
   }
   //----------------------------------------------------------------
   class GameStateSetup : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateRotateStack:
               if( false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.RemoveSplashScreen: // GameStateSetup.PerformAction()
               if (false == SetupNewGame(gi))
               {
                  returnStatus = "SetupNewGame() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.GameSetupHostGame:
               HostGameDialog hostDialog = new HostGameDialog();
               if (MainWindow.theGameViewerWindow is null)
               {
                  returnStatus = "MainWindow.theGameViewerWindow=null";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(GameSetupJoinGame): " + returnStatus);
               }
               else
               {
                  Option optionTownHost = gi.Options.Find("TownHost");
                  optionTownHost.IsEnabled = true;
                  if (true == hostDialog.ShowDialog())
                  {
                     if (null == GameEngine.theMultiplayerSessionManager)
                     {
                        returnStatus = "Multiplayer session manager is not available";
                        Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
                     }
                     else
                     {
                        GameEngine.theGameType = GameType.MultiPlayerHost;
                          HostSessionResultDataTranferObject hostResult = GameEngine.theMultiplayerSessionManager.StartHosting(gi, hostDialog.SessionName, hostDialog.Port, hostDialog.HostAddress);
                        if (false == hostResult.IsSuccess || null == hostResult.Session)
                        {
                           returnStatus = "Unable to host multiplayer game: " + hostResult.ErrorMessage;
                           Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
                           MessageBox.Show("Unable to host multiplayer game.\n\n" + hostResult.ErrorMessage, "Host Game");
                        }
                        else
                        {
                           SetCommand(gi, action, GameAction.GameSetupStartingTownsplayerSetRoll, "e002");
                           StringBuilder hostMessage = new StringBuilder();
                           hostMessage.Append("Hosting started.\n\n");
                           hostMessage.Append("Session Id: ");
                           hostMessage.Append(hostResult.Session.SessionId);
                           hostMessage.Append("\nJoin Code: ");
                           hostMessage.Append(hostResult.Session.JoinCode);
                           hostMessage.Append("\nClient Address: ");
                           hostMessage.Append(MultiplayerSessionManager.BuildServerAddress(hostResult.Session.HostAddress, hostResult.Session.HostPort));
                           hostMessage.Append("\n\nThis first scaffold hosts the Alien side locally and exposes a gRPC endpoint for the Town player.");
                           MessageBox.Show(hostMessage.ToString(), "Host Game");
                        }
                     }
                  }
               }
               break;
            case GameAction.GameSetupJoinGame:
               JoinGameDialog joinDialog = new JoinGameDialog();
               if (MainWindow.theGameViewerWindow is null)
               {
                  returnStatus = "MainWindow.theGameViewerWindow=null";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(GameSetupJoinGame): " + returnStatus);
               }
               else
               {
                  Option optionAlienClient = gi.Options.Find("AlienClient");
                  optionAlienClient.IsEnabled = true;
                  GameEngine.theGameType = GameType.MultiPlayerJoin;
                  joinDialog.Owner = MainWindow.theGameViewerWindow;
                  if (true == joinDialog.ShowDialog())
                  {
                     if (null == GameEngine.theMultiplayerSessionManager)
                     {
                        returnStatus = "Multiplayer session manager is not available";
                        Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
                     }
                     else
                     {
                        JoinSessionResultDataTranferObject joinResult = GameEngine.theMultiplayerSessionManager.JoinSession(joinDialog.ServerAddress, joinDialog.SessionId, joinDialog.JoinCode);
                        if (false == joinResult.IsSuccess || null == joinResult.Session || null == joinResult.State)
                        {
                           returnStatus = "Unable to join multiplayer game: " + joinResult.ErrorMessage;
                           Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
                        }
                        else
                        {
                           if (false == MultiplayerStateApplier.ApplyVisibleState(gi, joinResult.State, MultiplayerRole.Town))
                           {
                              returnStatus = "Failed to apply the visible host state";
                              Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
                           }
                           else
                           {
                              StringBuilder joinMessage = new StringBuilder();
                              joinMessage.Append("Joined multiplayer session as the Town side.\n\n");
                              joinMessage.Append("Session: ");
                              joinMessage.Append(joinResult.Session.SessionName);
                              joinMessage.Append("\nHost: ");
                              joinMessage.Append(joinResult.Session.HostAddress);
                              joinMessage.Append(":");
                              joinMessage.Append(joinResult.Session.HostPort.ToString());
                              joinMessage.Append("\n\nThis first scaffold loads the host's visible state into the client. Full live turn replication is the next step.");
                              MessageBox.Show(joinMessage.ToString(), "Join Game");
                           }
                        }
                     }
                  }
               }
               break;
            case GameAction.GameSetupPlayAlien:
               Option optionAlienSolo = gi.Options.Find("AlienSolo");
               optionAlienSolo.IsEnabled = true;
               GameEngine.theGameType = GameType.SinglePlayerAlien;
               gi.PlayerAlien = new PlayerAlienHuman();
               gi.PlayerTown = new PlayerTownComputer();
               SetCommand(gi, action, GameAction.GameSetupStartingTownsplayerSetRoll, "e002");
               break;
            case GameAction.GameSetupPlayTownsperson:
               Option optionTownSolo = gi.Options.Find("TownSolo");
               optionTownSolo.IsEnabled = true;
               GameEngine.theGameType = GameType.SinglePlayerTown;
               gi.PlayerAlien = new PlayerAlienComputer();
               gi.PlayerTown = new PlayerTownHuman();
               SetCommand(gi, action, GameAction.GameSetupStartingTownsplayerSetRoll, "e002");
               Option option = gi.Options.Find("AutoSetupTown");
               if (true == option.IsEnabled)
               {
                  if (false == AutoSetupNewTownSoloGame(gi))
                  {
                     returnStatus = "AutoSetupNewGame() returned false";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
                  }
                  action = GameAction.RandomMovementStartTowns;
                  SetCommand(gi, action, GameAction.DieRollActionNone, "e005");
               }
               break;
            case GameAction.GameSetupStartingTownsplayerSetRoll:
               if( Utilities.NO_RESULT == gi.DieResults[key][0])
               {
                  gi.DieResults[key][0] = dieRoll;
                  gi.DieRollAction = GameAction.DieRollActionNone;
                  if( false == gi.PlayerTown.GetStartingTownCounter(gi, dieRoll))
                  {
                     returnStatus = "Get_StartingTownsperson() returned false";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(GameSetupStartingTownsplayerSetRoll): " + returnStatus);
                  }
               }
               else
               {
                  if( false == gi.PlayerAlien.GetNextState(gi, ref action))
                  {
                     returnStatus = "Get_NextState() returned false";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(GameSetupStartingTownsplayerSetRoll): " + returnStatus);
                  }
               }
               break;
            case GameAction.GameSetupStartingAlienSetRoll:
               if (Utilities.NO_RESULT == gi.DieResults[key][0])
               {
                  gi.DieResults[key][0] = dieRoll;
               }
               else if (Utilities.NO_RESULT == gi.DieResults[key][1])
               {
                  if (gi.DieResults[key][0] < 5)
                     gi.DieResults[key][0] = Utilities.NO_RESULT;
                  else
                     gi.DieResults[key][1] = dieRoll;
               }
               else
               {
                  if( false == gi.PlayerAlien.GetStartingAlienCounters(gi))
                  {
                     returnStatus = "Get_StartingAlien() returned false";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(GameSetupStartingAlienSetRoll): " + returnStatus);
                  }
                  gi.DieResults[key][0] = Utilities.NO_RESULT;
                  gi.DieResults[key][1] = Utilities.NO_RESULT;
               }
               break;
            case GameAction.GameSetupShowMap:
               SetCommand(gi, action, GameAction.DieRollActionNone, "e004");
               if ( false == TableMgr.CreateTownspeople(gi))
               {
                  returnStatus = "Create_Townspeople() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               else if( false == AssignStartingTownsplayer(gi))
               {
                  returnStatus = "Assign_StartingTownsplayer() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               else if (false == AssignStartingAlien(gi))
               {
                  returnStatus = "Assign_StartingAlien() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               else if (false == AddStartingTestingState(gi)) // TestingStartAmbush
               {
                  returnStatus = "Add_StartingTestingState() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.GameSetupRandomMovementSetup:
               if( false == StartNewTurn(gi, ref action))
               {
                  returnStatus = "Start_NewTurn() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateSetup.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
      private bool SetupNewGame(IGameInstance gi)
      {
         PrintDiagnosticInfoToLog();
         gi.GamePhase = GamePhase.GameSetup;
         gi.Statistics = new GameStatistics();
         gi.Statistics.SetOriginalGameStatistics();
         //-------------------------------------------------------
         gi.DieRollAction = GameAction.DieRollActionNone;
         //-------------------------------------------------------
         Logger.Log(LogEnum.LE_SHOW_MIM_CLEAR, "Setup_NewGame(): gi.MapItemMoves.Clear()");
         gi.MapItemMoves.Clear();
         return true;
      }
      private bool AutoSetupNewTownSoloGame(IGameInstance gi)
      {
         int die = Utilities.RandomGenerator.Next(6) + 1;
         gi.DieRollAction = GameAction.DieRollActionNone;
         if (false == gi.PlayerTown.GetStartingTownCounter(gi, die))
         {
            Logger.Log(LogEnum.LE_ERROR, "AutoSetup_NewTownSoloGame(): Get_StartingTownsperson() returned false");
            return false;
         }
         //-------------------------------------------------
         if (false == gi.PlayerAlien.GetStartingAlienCounters(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "AutoSetup_NewTownSoloGame(): Get_StartingAlienCounters() returned false");
            return false;
         }
         //-------------------------------------------------
         if (false == TableMgr.CreateTownspeople(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "AutoSetup_NewTownSoloGame(): Create_Townspeople() returned false");
            return false;
         }
         if (false == AssignStartingTownsplayer(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "AutoSetup_NewTownSoloGame(): Assign_StartingTownsplayer() returned false");
            return false;
         }
         if (false == AssignStartingAlien(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "AutoSetup_NewTownSoloGame(): Assign_StartingAlien() returned false");
            return false;
         }
         if (false == AddStartingTestingState(gi)) // TestingStartAmbush
         {
            Logger.Log(LogEnum.LE_ERROR, "AutoSetup_NewTownSoloGame(): Add_StartingTestingState() returned false");
            return false;
         }
         //-------------------------------------------------
         if (false == ChooseRandomMovePeopleAndDest(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "AutoSetup_NewTownSoloGame(): Choose_RandomMovePeopleAndDest() returned false");
            return false;
         }
         //-------------------------------------------------
         gi.GameTurn++;
         if (false == ResetPhase(gi, GamePhase.RandomMovement))
         {
            Logger.Log(LogEnum.LE_ERROR, "AutoSetup_NewTownSoloGame(): Reset_Phase() returned false");
            return false;
         }
         return true;
      }
      private bool AssignStartingTownsplayer(IGameInstance gi)
      {
         string name = gi.StartingTownspeople[0];
         if (true == String.IsNullOrEmpty(name))
         {
            Logger.Log(LogEnum.LE_ERROR, "Assign_StartingTownsplayer():  gi.PlayerTown.StartingTownspeople[0] is empty");
            return false;
         }
         IMapItem? startingTownsplayer = gi.Stacks.FindMapItem(name);
         if( null == startingTownsplayer)
         {
            Logger.Log(LogEnum.LE_ERROR, "Assign_StartingTownsplayer(): startingTownsplayer=null for name=" + name);
            return false;
         }
         startingTownsplayer.IsControlled = true;
         return true;
      }
      private bool AssignStartingAlien(IGameInstance gi)
      {
         string name = gi.StartingTownspeople[1];
         if (true == String.IsNullOrEmpty(name))
         {
            Logger.Log(LogEnum.LE_ERROR, "Assign_StartingTownsplayer():  gi.PlayerAlien.StartingTownspeople[0] is empty");
            return false;
         }
         IMapItem? startingAlien = gi.Stacks.FindMapItem(name);
         if (null == startingAlien)
         {
            Logger.Log(LogEnum.LE_ERROR, "Assign_StartingAlien(): startingAlien=null for name=" + name);
            return false;
         }
         Logger.Log(LogEnum.LE_SHOW_ALIEN_ADD, "Assign_StartingAlien(): AddUnknownAlien() startingAlien=" + startingAlien.ToString());
         gi.AddUnknownAlien(startingAlien);
         //------------------------------------
         name = gi.StartingTownspeople[2];
         if (true == String.IsNullOrEmpty(name))
         {
            Logger.Log(LogEnum.LE_ERROR, "Assign_StartingTownsplayer():  gi.PlayerAlien.StartingTownspeople[1] is empty");
            return false;
         }
         startingAlien = gi.Stacks.FindMapItem(name);
         if (null == startingAlien)
         {
            Logger.Log(LogEnum.LE_ERROR, "Assign_StartingAlien(): startingAlien=null for name=" + name);
            return false;
         }
         Logger.Log(LogEnum.LE_SHOW_ALIEN_ADD, "Assign_StartingAlien(): AddUnknownAlien() startingAlien=" + startingAlien.ToString() );
         gi.AddUnknownAlien(startingAlien);
         return true;
      }
      private bool AddStartingTestingState(IGameInstance gi)
      {
         //gi.GameTurn = 11;
         //string name = Utilities.RemoveSpaces(TableMgr.PAPERBOY);
         //IMapItem? mi = gi.Stacks.FindMapItem(name);
         //if( null == mi )
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.SUPERMARKET_MGR);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.TELLER);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.DEPUTY);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.BANK_PRESIDENT);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.CHECKOUTGIRL);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.PLUMBER);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.STATION_ATTENDANT);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.BAR_OWNER);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.FIRE_CHIEF);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.MINSTER);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.PLUMBER);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.MAYOR);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.WELDER);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.TAILOR);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         ////----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.REPAIR_SHOP_OWNER);  // 5, 9, 7
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         //----------------------------
         //name = Utilities.RemoveSpaces(TableMgr.WIFE);
         //mi = gi.Stacks.FindMapItem(name);
         //if (null == mi)
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_StartingTestingState(): unable to find mi=" + name + " Stacks=" + gi.Stacks.ToString());
         //   return false;
         //}
         //gi.AddControlled(mi);
         //----------------------------
         return true;
      }
   }
   //----------------------------------------------------------------
   class GameStateRandomMovement : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateShowFeatEnd:
               if (false == ChooseRandomMovePeopleAndDest(gi)) // setup for next Random Move Phase
               {
                  returnStatus = "Choose_RandomMovePeopleAndDest() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(): " + returnStatus);
               }
               action = GameAction.RandomMovementStartTowns;
               SetCommand(gi, action, GameAction.DieRollActionNone, "e005");
               break;
            case GameAction.RandomMovementStartTowns:
               if (false == ChooseRandomMovePeopleAndDest(gi))
               {
                  returnStatus = "Create_RandomMoves() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.RandomMovementTownsShow:
               if( false == gi.PlayerAlien.BlockRandomMoves(gi))
               {
                  returnStatus = "Create_RandomMoves() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(): " + returnStatus);
               }
               else if (false == CreateRandomMoves(gi))
               {
                  returnStatus = "Create_RandomMoves() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(RandomMovementConfirmed): " + returnStatus);
               }
               SetCommand(gi, action, GameAction.DieRollActionNone, "e005t");
               break;
            case GameAction.RandomMovementTownAck:
               if (true == gi.IsAlienAckedRandomMovement)
               {
                  foreach (IStack stack in gi.Stacks) // reset IsMovingThisTurn=false due to any random movement
                  {
                     foreach (IMapItem mi in stack.MapItems) // GameStateRandomMovement.PerformAction(RandomMovementConfirmed)
                        mi.IsMovingThisTurn = false;
                  }
                  if ( false == ResetPhase(gi, GamePhase.AlienMovement))
                  {
                     returnStatus = "Reset_Phase() returned false";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(RandomMovementConfirmed): " + returnStatus);
                  }
                  SetCommand(gi, action, GameAction.DieRollActionNone, "e006t");
                  if (false == gi.PlayerAlien.PerformMoves(gi))
                  {
                     returnStatus = "Create_Moves() returned false";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(): " + returnStatus);
                  }
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateRandomMovement.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateRandomMovement.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
      public bool CreateRandomMoves(IGameInstance gi)
      {
         for (int i = 0; i < gi.RandomMoves.Count; i++)
         {
            RandomMoveData rmd = gi.RandomMoves[i];
            IMapItem? mi = gi.Stacks.FindMapItem(rmd.myName);
            if (mi == null)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_RandomMoves(): mi=null for " + rmd.myName);
               return false;
            }
            if ((true == mi.IsTiedUp) || (true == mi.IsKnockedout) || (true == mi.IsKilled))
               continue;
            string buildingName = rmd.myBuildingName;
            mi.Movement *= 2; // Movement is doubled during Random Movement
            ITerritory? newTerritory = Territories.theTerritories.Find(buildingName);
            if (null == newTerritory)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_RandomMoves(): unable to find buildingName=" + buildingName);
               return false;
            }
            //-----------------------------------------
            Logger.Log(LogEnum.LE_SHOW_RANDOM_MOVE, "Create_RandomMoves(): mi=" + mi.Name + " entering t=" + newTerritory.ToString());
            IMapItemMove? mim = gi.CreateMapItemMove(mi, newTerritory);
            if (null == mim)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_RandomMoves(): Create_MapItemMove() returned null");
               return false;
            }
            if( null == mim.BestPath )
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_RandomMoves(): Create_MapItemMove() mim.BestPath = null");
               return false;
            }
            //-----------------------------------------
            int count = 10;
            while(0 < count--)
            {
               int territoryCount = mim.BestPath.Territories.Count;
               if (0 == territoryCount) // do not move
                  break;
               ITerritory t = mim.BestPath.Territories.Last();
               IStack? stack = gi.Stacks.Find(t);
               if (null == stack)
                  break;
               int stackingCount = Territory.GetStackingCount(stack, mim.MapItem);
               Logger.Log(LogEnum.LE_SHOW_MIM_PATH_REDUCE, "Create_RandomMoves(): BEFORE sc=" + stackingCount.ToString() + " for mi=" + mim.MapItem.Name + " moving to t=" + t.ToString() + " in s=" + stack.ToString() + " mim=" + mim.ToString());
               if (3 < stackingCount) // cannot move to this territory because of stacking limits
               {
                  if(1 < territoryCount)
                  {
                     mim.NewTerritory = mim.BestPath.Territories[territoryCount - 2];
                     mim.BestPath.Territories.RemoveAt(territoryCount - 1);
                  }
                  else if (0 < mim.BestPath.Territories.Count)
                  {
                     mim.NewTerritory = mim.OldTerritory;
                     mim.BestPath.Territories.RemoveAt(territoryCount - 1);
                  }
                  else
                  {
                     Logger.Log(LogEnum.LE_ERROR, "Create_RandomMoves(): invalid state territoryCount=0");
                     return false;
                  }
                  Logger.Log(LogEnum.LE_SHOW_MIM_PATH_REDUCE, "Create_RandomMoves(): AFTER for mi=" + mim.MapItem.Name + " moving to t=" + t.ToString() + " in s=" + stack.ToString() + " mim=" + mim.ToString());
               }
               else
               {
                  break;
               }
            }
            if( count < 0 )
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_RandomMoves(): count < 0 for ");
               return false;
            }
            if (0 == mim.BestPath.Territories.Count) // do not move
               continue;
            gi.MapItemMoves.Add(mim);
         }
         return true;
      }
   }
   //----------------------------------------------------------------
   class GameStateAlienPlayerMovement : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateAlienPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateAlienPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateAlienPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
               break;
            case GameAction.UpdateShowFeatEnd:
               break;
            case GameAction.AlienMovementTownsShow:
               SetCommand(gi, action, GameAction.DieRollActionNone, "e007t");
               break;
            case GameAction.AlienMovementTownsAck:
               if (false == ResetPhase(gi, GamePhase.TownspersonMovement))
               {
                  returnStatus = "Reset_Phase() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateAlienPlayerMovement.PerformAction(RandomMovementConfirmed): " + returnStatus);
               }
               else if( false == CheckForTownMovement(gi, ref action)) // GameStateAlienPlayerMovement.PerformAction(RandomMovementConfirmed)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateAlienPlayerMovement.PerformAction(RandomMovementConfirmed): " + returnStatus);
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateAlienPlayerMovement.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateAlienPlayerMovement.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
   //----------------------------------------------------------------
   class GameStateTownPlayerMovement : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateRecoverToFlashing:
               if (false == CheckForTownMovement(gi, ref action)) // GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
               action = GameAction.AlienMovementTownsAck; // need to display flashing regions
               if (false == CheckForTownMovement(gi, ref action)) // GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd): " + returnStatus);
               }
               break;
            case GameAction.TownMovementTownPerforms:
               Logger.Log(LogEnum.LE_SHOW_MIM_CLEAR, "GameStateTownPlayerMovement.PerformAction(TownMovementTownPerforms)");
               gi.MapItemMoves.Clear();
               if (false == gi.PlayerTown.PerformTownMove(gi, ref action))
               {
                  returnStatus = "Perform_TownMove() returned false for " + action.ToString();
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(TownMovementTownPerforms): " + returnStatus);
               }
               else if (false == CheckForTownMovement(gi, ref action)) // GameStateTownPlayerMovement.PerformAction(TownMovementTownPerforms)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(RandomMovementConfirmed): " + returnStatus);
               }
               break;
            case GameAction.UpdateShowFeatEnd:
            case GameAction.TownMovementTownCompletes:
               if (false == CheckForConversations(gi, ref action))
               {
                  returnStatus = "CheckFor_Conversations() returned false in AlienAcksTownspersonMovement action";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateTownPlayerMovement.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
   //----------------------------------------------------------------
   class GameStateConversations : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               if (false == CheckForConversations(gi, ref action))
               {
                  returnStatus = "CheckFor_Conversations() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(ConversationsRoll): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               if (false == CheckForConversations(gi, ref action))
               {
                  returnStatus = "CheckFor_Conversations() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(ConversationsRoll): " + returnStatus);
               }
               break;
            case GameAction.UpdateRecoverToFlashing:
               if (false == CheckForConversations(gi, ref action)) // GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
            case GameAction.UpdateShowFeatEnd:
               if (false == CheckForConversations(gi, ref action))
               {
                  returnStatus = "CheckFor_Conversations() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(ConversationsRoll): " + returnStatus);
               }
               break;
            case GameAction.ConversationsRoll:
               if(2 != gi.SelectedMapItems.Count)
               {
                  returnStatus = " 2 != (gi.SelectedMapItems.Count=" + gi.SelectedMapItems.Count + ") gi.SelectedMapItems=" + gi.SelectedMapItems.ToString() ;
                  Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(ConversationsRoll): " + returnStatus);
               }
               else
               {
                  IMapItem? leftMapItem = gi.SelectedMapItems[0];
                  IMapItem? rightMapItem = gi.SelectedMapItems[1];
                  if( null == leftMapItem || null == rightMapItem )
                  {
                     returnStatus = " leftMapItem or rightMapItem = null";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(ConversationsRoll): " + returnStatus);
                  }
                  else
                  {
                     gi.Statistics.AddOne("NumConversations");
                     leftMapItem.IsConversedThisTurn = true;
                     int dieRollModifier = 0;
                     if (15 < rightMapItem.Influence)
                        dieRollModifier = 3;
                     else if (10 < rightMapItem.Influence)
                        dieRollModifier = 2;
                     else if (5 < rightMapItem.Influence)
                        dieRollModifier = 1;
                     if (8 < dieRoll + dieRollModifier)
                     {
                        gi.Statistics.AddOne("NumConversationsSuccess");
                        rightMapItem.IsConversedThisTurn = true; // if successful, no need to talk to in same turn
                        if (true == rightMapItem.IsAlienUnknown)
                        {
                           Logger.Log(LogEnum.LE_SHOW_ALIEN_ADD, "GameStateInfluences.PerformAction(): AddKnownAlien() rightMapItem=" + rightMapItem.ToString() + " dr=" + dieRoll.ToString() + " drm=" + dieRollModifier.ToString());
                           gi.AddKnownAlien(rightMapItem);    // GameStateConversations.PerformAction(ConversationsRoll)
                        }
                     }
                     if (false == CheckForConversations(gi, ref action))
                     {
                        returnStatus = "CheckFor_Conversations() returned false";
                        Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(ConversationsRoll): " + returnStatus);
                     }
                  }
               }
               break;
            case GameAction.ConversationsFinish:
               break;
            case GameAction.SkipTerritory:
               foreach (IMapItem mi in gi.SelectedMapItems)
                  mi.IsConversedThisTurn = true;
               if (false == CheckForConversations(gi, ref action))
               {
                  returnStatus = "CheckFor_Conversations() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(SkipTerritory): " + returnStatus);
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateConversations.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
   //----------------------------------------------------------------
   class GameStateInfluences : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateInfluences.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateInfluences.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateRecoverToFlashing:
               if (false == CheckForInfluences(gi, ref action)) // GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
            case GameAction.UpdateShowFeatEnd:
               if (false == CheckForInfluences(gi, ref action))
               {
                  returnStatus = "CheckFor_Influences() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateInfluences.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.InfluencesRoll:
               if (gi.SelectedMapItems.Count < 2)
               {
                  returnStatus = " 2 > (gi.SelectedMapItems.Count=" + gi.SelectedMapItems.Count + ")";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateInfluences.PerformAction(InfluencesRoll): " + returnStatus);
               }
               else
               {
                  gi.Statistics.AddOne("NumInfluences");
                  int indexOfLast = gi.SelectedMapItems.Count - 1;
                  IMapItem? rightMapItem = gi.SelectedMapItems[indexOfLast];
                  if( null == rightMapItem )
                  {
                     returnStatus = "rightMapItem = null";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateInfluences.PerformAction(InfluencesRoll): " + returnStatus);
                  }
                  else
                  {
                     rightMapItem.IsInfluencedThisTurn = true; // only allow one influence per turn
                     double totalInfluence = 0;
                     bool isImplantHeld = false;
                     for (int i = 0; i < indexOfLast; ++i)
                     {
                        IMapItem? influencer = gi.SelectedMapItems[i];
                        if (null == influencer)
                        {
                           returnStatus = "influencer=null for i=" + i.ToString();
                           Logger.Log(LogEnum.LE_ERROR, "GameStateInfluences.PerformAction(InfluencesRoll): " + returnStatus);
                        }
                        else
                        {
                           influencer.IsInfluencedThisTurn = true; // only allow one influence per turn
                           totalInfluence += (double)influencer.Influence;
                           Logger.Log(LogEnum.LE_SHOW_INFLUENCES, "GameStateInfluences.PerformAction(): mi=" + influencer.Name + " adding " + influencer.Influence.ToString() + " to totalInfluence = " + totalInfluence.ToString("F1") );
                           if (true == influencer.IsImplantHeld)
                              isImplantHeld = true;
                        }
                     }
                     double odds = totalInfluence / ((double)rightMapItem.Influence);
                     int dieThreshold;
                     if (3.999 < odds)
                        dieThreshold = 2;
                     else if (2.999 < odds)
                        dieThreshold = 3;
                     else if (1.999 < odds)
                        dieThreshold = 4;
                     else if (1.499 < odds)
                        dieThreshold = 5;
                     else if (0.999 < odds)
                        dieThreshold = 6;
                     else if (0.665 < odds)
                        dieThreshold = 7;
                     else if (0.499 < odds)
                        dieThreshold = 8;
                     else
                        dieThreshold = 9;
                     Logger.Log(LogEnum.LE_SHOW_INFLUENCES, "GameStateInfluences.PerformAction(): totalInfluence=" + totalInfluence.ToString("F1") + " r=" + rightMapItem.Influence.ToString() + " odds=" + odds.ToString("F1") + " threshold=" + dieThreshold.ToString() + " indexOfLast=" + indexOfLast.ToString());
                     int dieRollModifier = 0;
                     if (true == isImplantHeld) // Subtact one if a controlled person holds evidence of an implant.
                        ++dieRollModifier;
                     if (true == rightMapItem.IsSkeptical) 
                        --dieRollModifier;
                     if (true == rightMapItem.IsWary)  
                        ++dieRollModifier;
                     int dieRollWithMod = dieRoll + dieRollModifier;
                     Logger.Log(LogEnum.LE_SHOW_INFLUENCES, "GameStateInfluences.PerformAction(): odds=" + odds.ToString("F1") + " r=" + rightMapItem.ToString() + " (dr=" + dieRoll.ToString() + ") + (m=" + dieRollModifier.ToString() + ") ??? (t=" + dieThreshold.ToString() + ")"); 
                     if (dieThreshold < dieRollWithMod) // Check for alien.  If alien, let user know it is discovered. Else, make the townsperson controlled.
                     {
                        gi.Statistics.AddOne("NumInfluencesSuccess");
                        if (true == rightMapItem.IsAlienUnknown)
                        {
                           Logger.Log(LogEnum.LE_SHOW_ALIEN_ADD, "GameStateInfluences.PerformAction(): CONVINCED - AddKnownAlien() rightMapItem=" + rightMapItem.ToString() + " (dr=" + dieRoll.ToString() + ") + (m=" + dieRollModifier.ToString()  + ") >= (t=" + dieThreshold.ToString() + ")");
                           gi.AddKnownAlien(rightMapItem); // GameStateInfluences.PerformAction(InfluencesRoll)
                        }
                        else
                        {
                           Logger.Log(LogEnum.LE_SHOW_TOWNS_ADD, "GameStateInfluences.PerformAction(): CONVINCED - AddControlled() rightMapItem=" + rightMapItem.ToString() + " (dr=" + dieRoll.ToString() + ") + (m=" + dieRollModifier.ToString() + ") >= (t=" + dieThreshold.ToString() + ")");
                           gi.AddControlled(rightMapItem); // GameStateInfluences.PerformAction(InfluencesRoll)
                        }
                     }
                     else
                     {
                        if (false == rightMapItem.IsWary)  // wary people cannot become skeptical
                        {
                           Logger.Log(LogEnum.LE_SHOW_SKEPTICAL_ADD, "GameStateInfluences.PerformAction(): NO EFFECT - Add Skeptical rightMapItem=" + rightMapItem.ToString() + " (dr=" + dieRoll.ToString() + ") + (m=" + dieRollModifier.ToString() + ") <>=> (t=" + dieThreshold.ToString() + ")"); 
                           rightMapItem.IsSkeptical = true;
                        }
                     }
                     if ("OK" == returnStatus)
                     {
                        if (false == CheckForInfluences(gi, ref action))
                        {
                           returnStatus = "CheckFor_Influences() returned false";
                           Logger.Log(LogEnum.LE_ERROR, "GameStateInfluences.PerformAction(): " + returnStatus);
                        }
                     }
                  }
               }
               break;
            case GameAction.InfluencesFinish:
               break;
            case GameAction.SkipTerritory:
               foreach (IMapItem mi in gi.SelectedMapItems)
                  mi.IsInfluencedThisTurn = true;
               if (false == CheckForInfluences(gi, ref action))
               {
                  returnStatus = "CheckFor_Influences() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(SkipTerritory): " + returnStatus);
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateInfluences.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateInfluences.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
   //----------------------------------------------------------------
   class GameStateCombat : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateRecoverToFlashing:
               if (false == CheckForCombats(gi, ref action)) // GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
            case GameAction.UpdateShowFeatEnd:
            case GameAction.CombatsSelect: // handled in the GameViewWindow.xaml.cs file
               if (false == CheckForCombats(gi, ref action))
               {
                  returnStatus = "Check_ForCombats() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsSelect): " + returnStatus);
               }
               break;
            case GameAction.CombatsRoll:
               Logger.Log(LogEnum.LE_SHOW_MIM_CLEAR, "GameStateCombat.PerformAction(CombatsRoll)");
               gi.MapItemMoves.Clear();
               if (null == gi.MapItemCombat)
               {
                  returnStatus = "MapItemCombat=null";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsRoll): " + returnStatus);
               }
               else
               {
                  bool isZebulonPartOfAttackers = false;
                  bool isZebulonPartOfDefenders = false;
                  foreach (IMapItem attacker in gi.MapItemCombat.Attackers)
                  {
                     attacker.IsCombatThisTurn = true;
                     if (gi.Zebulon.Name == attacker.Name)
                        isZebulonPartOfAttackers = true;
                  }
                  foreach (IMapItem defender in gi.MapItemCombat.Defenders)
                  {
                     defender.IsCombatThisTurn = true;
                     if (gi.Zebulon.Name == defender.Name)
                        isZebulonPartOfDefenders = true;
                  }
                  IMapItem? firstAttacker = gi.MapItemCombat.Attackers[0];
                  IMapItem? firstDefender = gi.MapItemCombat.Defenders[0];
                  if ((null == firstAttacker) || (null == firstDefender)) 
                  {
                     returnStatus = "firstAttacker=null or firstDefender=null";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsRoll): " + returnStatus);
                  }
                  else
                  {
                     if (true == firstAttacker.IsControlled) // If Town attacks unknown alien, make it known alien
                     {
                        foreach (IMapItem defender in gi.MapItemCombat.Defenders)
                        {
                           if (true == defender.IsAlienUnknown)
                           {
                              Logger.Log(LogEnum.LE_SHOW_ALIEN_ADD, "GameStateCombat.PerformAction(CombatsRoll): AddKnownAlien() defender=" + defender.ToString());
                              gi.AddKnownAlien(defender);
                           }
                        }
                     }
                     else
                     {
                        foreach (IMapItem attacker in gi.MapItemCombat.Attackers)
                        {
                           if (true == attacker.IsAlienUnknown)
                           {
                              Logger.Log(LogEnum.LE_SHOW_ALIEN_ADD, "GameStateCombat.PerformAction(CombatsRoll): AddKnownAlien() attacker=" + attacker.ToString() );
                              gi.AddKnownAlien(attacker);
                           }
                        }
                     }
                     //----------------------------------------------
                     Logger.Log(LogEnum.LE_SHOW_COMBATS, "GameStateCombat.PerformAction(CombatsRoll): Combat=" + gi.MapItemCombat.ToString() + " action=" + action.ToString() + " dr=" + dieRoll.ToString() + " 1stA=" + firstAttacker.Name + " in " + firstAttacker.TerritoryCurrent.ToString());
                     switch (gi.MapItemCombat.Result)
                     {
                        case CombatResult.DefenderWins:
                           if ((true == firstAttacker.IsControlled) && (true == firstDefender.IsAlien()))
                           {
                              gi.Statistics.AddOne("NumCombats");  // GameStateCombat.PerformAction(CombatsRoll) - DefenderWins
                              gi.Statistics.AddOne("NumAlienWin");
                           }   
                           else if ((false == firstDefender.IsControlled) && (true == firstAttacker.IsAlien()))
                           {
                              gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - DefenderWins
                              gi.Statistics.AddOne("NumTownWin"); // GameStateCombat.PerformAction(CombatsRoll) - DefenderWins
                           }
                           if (true == isZebulonPartOfAttackers)
                              gi.Zebulon.IsKilled = true;
                           else
                              action = GameAction.CombatDefenderWin;
                           Logger.Log(LogEnum.LE_SHOW_COMBATS, "GameStateCombat.PerformAction(CombatsRoll): DEFENDER_WINS Combat=" + gi.MapItemCombat.ToString() );
                           break;
                        case CombatResult.AttackerWins:
                           if ((true == firstAttacker.IsControlled) && (true == firstDefender.IsAlien()))
                           {
                              gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - AttackerWins
                              gi.Statistics.AddOne("NumTownWin"); // GameStateCombat.PerformAction(AttackerWins) - AttackerWins
                           }
                           else if ((false == firstDefender.IsControlled) && (true == firstAttacker.IsAlien()))
                           {
                              gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - AttackerWins
                              gi.Statistics.AddOne("NumAlienWin"); // GameStateCombat.PerformAction(CombatsRoll) - AttackerWins
                           }
                           if (true == isZebulonPartOfDefenders)
                              gi.Zebulon.IsKilled = true;
                           else
                              action = GameAction.CombatAttackerWin;
                           Logger.Log(LogEnum.LE_SHOW_COMBATS, "GameStateCombat.PerformAction(CombatsRoll): ATTACKER_WINS Combat=" + gi.MapItemCombat.ToString());
                           break;
                        case CombatResult.AttackerFlees:
                           if (true == isZebulonPartOfAttackers)
                           {
                              gi.Zebulon.IsKilled = true;
                              gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - AttackerFlees
                              gi.Statistics.AddOne("NumAlienFlee");
                           }
                           else
                           {
                              if (false == CreateMapItemFlees(gi, gi.MapItemCombat.Attackers))
                              {
                                 returnStatus = "CreateMapItemFlee() returned false";
                                 Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsRoll): " + returnStatus);
                              }
                              if ((true == firstAttacker.IsControlled) && (true == firstDefender.IsAlien()))
                              {
                                 action = GameAction.CombatTownFlee;
                                 SetCommand(gi, action, GameAction.DieRollActionNone, "e011tf");
                                 gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - AttackerFlees
                                 gi.Statistics.AddOne("NumTownFlee");
                              }
                              else if ((false == firstDefender.IsControlled) && (true == firstAttacker.IsAlien()))
                              {
                                 action = GameAction.CombatAlienFlee;
                                 SetCommand(gi, action, GameAction.DieRollActionNone, "e011af");
                                 gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - AttackerFlees
                                 gi.Statistics.AddOne("NumAlienFlee");
                              }
                              else // when combat vs uncontrolled should be automatic win and no chance of fleeing
                              {
                                 returnStatus = "1-invalid state reached ";
                                 Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsRoll): " + returnStatus);
                              }
                           }
                           break;
                        case CombatResult.DefenderFlees:
                           if (true == isZebulonPartOfDefenders)
                           {
                              gi.Zebulon.IsKilled = true;
                              gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - DefenderFlees
                              gi.Statistics.AddOne("NumAlienFlee");
                           }
                           else
                           {
                              if (false == CreateMapItemFlees(gi, gi.MapItemCombat.Defenders))
                              {
                                 returnStatus = "CreateMapItemFlee() returned false";
                                 Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsRoll): " + returnStatus);
                              }
                              if ((true == firstAttacker.IsControlled) && (true == firstDefender.IsAlien()))
                              {
                                 action = GameAction.CombatAlienFlee;
                                 SetCommand(gi, action, GameAction.DieRollActionNone, "e011af");
                                 gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - DefenderFlees
                                 gi.Statistics.AddOne("NumAlienFlee");
                              }
                              else if ((true == firstDefender.IsControlled) && (true == firstAttacker.IsAlien()))
                              {
                                 action = GameAction.CombatTownFlee;
                                 SetCommand(gi, action, GameAction.DieRollActionNone, "e011tf");
                                 gi.Statistics.AddOne("NumCombats"); // GameStateCombat.PerformAction(CombatsRoll) - DefenderFlees
                                 gi.Statistics.AddOne("NumTownFlee");
                              }
                              else // when combat vs uncontrolled should be automatic win and no chance of fleeing
                              {
                                 returnStatus = "2-invalid state reached firstAttacker=" + firstAttacker.ToString() + " firstDefender=" + firstDefender.ToString();
                                 Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsRoll): " + returnStatus);
                              }
                           }
                           break;                   
                        default:
                           returnStatus = "invalid CombatResult=" + gi.MapItemCombat.Result.ToString();
                           Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsRoll): " + returnStatus);
                           break;
                     }
                     //---------------------------------------
                     if( true == gi.Zebulon.IsKilled)
                     {
                        gi.Statistics.AddOne("NumZebulonKills");
                        if ( false == CheckForEndOfGame(gi, ref action)) // GameStateCombat.PerformAction(CombatsRoll) - Zebulon killed in combat
                        {
                           returnStatus = "Check_ForEndOfGame() returned false";
                           Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsRoll): " + returnStatus);
                        }
                     }
                  }
               }
               break;
            case GameAction.CombatShowFleeMove:
               if (false == CheckForCombats(gi, ref action))
               {
                  returnStatus = "Check_ForCombats() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.CombatsRetreatStart: // handled in GameViewerWindow to highlight territories for user to choose 
               SetCommand(gi, action, GameAction.DieRollActionNone, "e011ts");
               break;
            case GameAction.CombatsRetreatShow:  // user selected territory
               Logger.Log(LogEnum.LE_SHOW_MIM_CLEAR, "GameStateCombat.PerformAction(CombatsRetreatShow): Clear any retreats");
               gi.MapItemMoves.Clear();
               if ( 0 == gi.SelectedMapItems.Count )
               {
                  returnStatus = "gi.SelectedMapItems.Count=0";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
               }
               else if (null == gi.SelectedTerritory)
               {
                  returnStatus = "gi.SelectedTerritory=null";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
               }
               else
               {
                  IMapItem? mi = gi.SelectedMapItems[0];
                  if( null == mi )
                  {
                     returnStatus = "gi.SelectedMapItems[0]=null";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
                  }
                  else
                  {
                     Logger.Log(LogEnum.LE_SHOW_COMBATS, "GameStateCombat.PerformAction(CombatsRetreatShow): mi=" + mi.Name + " retreating to t=" + gi.SelectedTerritory.ToString());
                     IMapItemMove? mim = gi.CreateMapItemMove(mi, gi.SelectedTerritory);
                     if (null == mim)
                     {
                        returnStatus = "Create_MapItemMove() returned false";
                        Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
                     }
                     else
                     {
                        gi.SelectedMapItems.Clear();       // once moved, do not allow additional movement
                        mi.MovementUsed = mi.Movement - 1; // only allow retreating one space
                        gi.MapItemMoves.Add(mim);
                     }
                  }
               }
               break;
            case GameAction.CombatsFinish:
               Logger.Log(LogEnum.LE_SHOW_COMBATS, "GameStateCombat.PerformAction(CombatsFinish): Combat Finished");
               CompleteCombatPhase(gi);
               if (false == CheckForIterogations(gi, ref action))
               {
                  returnStatus = "CheckFor_Iterogations() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(CombatsFinish): " + returnStatus);
               }
               break;
            case GameAction.SkipTerritory:
               foreach (IMapItem mi in gi.SelectedMapItems)
                  mi.IsCombatThisTurn = true;
               if (false == CheckForCombats(gi, ref action))
               {
                  returnStatus = "Check_ForCombats() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateConversations.PerformAction(SkipTerritory): " + returnStatus);
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateCombat.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateCombat.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
      public bool CreateMapItemFlees(IGameInstance gi, IMapItems mapItems)
      {
         foreach (IMapItem mi in mapItems)
         {
            int die1 = Utilities.RandomGenerator.Next(5);
            int die2 = Utilities.RandomGenerator.Next(6);
            string name = TableMgr.GetTownspersonName(die1, die2);
            if ("ERROR" == name)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_MapItemFlees(): TableMgr.GetTownspersonName() returned ERROR");
               return false;
            }
            //------------------------------------------------------------
            string? buildingName = mi.TerritoryCurrent.ToString();
            if( null == buildingName )
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_MapItemFlees(): TableMgr.GetTownspersonName() buildingName=null");
               return false;
            }
            string fullBuildingName = "";
            int count = 1000;
            while(0 < count) // need to find a building name that is different than current buildname
            {
               die1 = Utilities.RandomGenerator.Next(5);
               die2 = Utilities.RandomGenerator.Next(6);
               fullBuildingName = TableMgr.GetTargetBuildingName(die1, die2); // Find the target building location.
               if ("ERROR" == fullBuildingName)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Create_MapItemFlees(): GetTargetBuildingName() returned ERROR for die1=" + die1.ToString() + " die2=" + die2.ToString());
                  return false;
               }
               if (false == fullBuildingName.Contains(buildingName))
                  break;
            }
            if(count < 0)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_MapItemFlees(): count < 0");
               return false;
            }

            mi.Movement *= 2; // Movement is doubled when combat results in Attacker or Defender fleeing
            ITerritory? newTerritory = Territories.theTerritories.Find(fullBuildingName);
            if (null == newTerritory)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_MapItemFlees(): unable to find buildingName=" + fullBuildingName);
               return false;
            }
            //-----------------------------------------
            Logger.Log(LogEnum.LE_SHOW_COMBATS, "Create_MapItemFlee(): mi=" + mi.Name + " fleeing to t=" + newTerritory.Name);
            IMapItemMove? mim = gi.CreateMapItemMove(mi, newTerritory);
            if (null == mim)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_MapItemFlees(): Create_MapItemMove() returned null");
               return false;
            }
            gi.MapItemMoves.Add(mim);
         }
         return true;
      }
   }
   //----------------------------------------------------------------
   class GameStateIterrogations : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateRecoverToFlashing:
               if (false == CheckForIterogations(gi, ref action)) // GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
            case GameAction.UpdateShowFeatEnd:
               if (false == CheckForIterogations(gi, ref action))
               {
                  returnStatus = "CheckFor_Iterogations() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(Interrogations_Guess): " + returnStatus);
               }
               break;
            case GameAction.InterrogationsSelect:
               break;
            case GameAction.InterrogationsPerform:
               if( 1 != gi.SelectedMapItems.Count)
               {
                  returnStatus = "invalid state: 1 != gi.SelectedMapItems.Count";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(Interrogations_Perform): " + returnStatus);
               }
               else
               {
                  IMapItem? mi = gi.SelectedMapItems[0];
                  if( null == mi )
                  {
                     returnStatus = "mi=null";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(Interrogations_Perform): " + returnStatus);
                  }
                  else
                  {
                     mi.IsInterrogated = true;
                     gi.NumTownGuessesForZebulonLocation = 4;
                  }
               }
               break;
            case GameAction.InterrogationsGuess:
               if (null == gi.SelectedTerritory)
               {
                  returnStatus = "SelectedTerritory=null";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(): " + returnStatus);
               }
               else
               {
                  if( gi.SelectedTerritory.ToString() == gi.Zebulon.TerritoryCurrent.ToString())
                  {
                     gi.NumTownGuessesForZebulonLocation = 0;
                     gi.Zebulon.IsAlienKnown = true;
                  }
                  else
                  {
                     gi.ZebulonTerritories.Add(gi.SelectedTerritory);
                     gi.SelectedTerritory = null;  
                     gi.NumTownGuessesForZebulonLocation--;
                  }
                  if( 0 == gi.NumTownGuessesForZebulonLocation)
                  {
                     if( true == gi.Zebulon.IsAlienKnown  )
                        SetCommand(gi, action, GameAction.DieRollActionNone, "e012t2");
                     else
                        SetCommand(gi, action, GameAction.DieRollActionNone, "e012t1");
                  }
               }
               break;
            case GameAction.InterrogationsFinish:
               if (false == CheckForIterogations(gi, ref action))
               {
                  returnStatus = "CheckFor_Iterogations() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(Interrogations_Guess): " + returnStatus);
               }
               break;
            case GameAction.SkipTerritory:
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateIterrogations.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
   //----------------------------------------------------------------
   class GameStateImplantRemoval : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateIterrogations.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateRecoverToFlashing:
               if (false == CheckForImplantRemovals(gi, ref action)) // GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd)
               {
                  returnStatus = "CheckFor_TownOverstack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateTownPlayerMovement.PerformAction(UpdateLoadingGameEnd): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
            case GameAction.UpdateShowFeatEnd:
               if (false == CheckForImplantRemovals(gi, ref action))
               {
                  returnStatus = "Check_ForImplantRemovals() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.ImplantRemovalsRoll:
               if (2 != gi.SelectedMapItems.Count)
               {
                  returnStatus = " 2 != (gi.SelectedMapItems.Count=" + gi.SelectedMapItems.Count + ")";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(ImplantRemovalsRoll): " + returnStatus);
               }
               else
               {
                  gi.Statistics.AddOne("NumImplantRemovals");
                  IMapItem? leftMapItem = gi.SelectedMapItems[0];
                  IMapItem? rightMapItem = gi.SelectedMapItems[1];
                  if (null == leftMapItem || null == rightMapItem)
                  {
                     returnStatus = " leftMapItem or rightMapItem = null";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(ImplantRemovalsRoll): " + returnStatus);
                  }
                  else
                  {
                     string result = TableMgr.GetImplantRemovalResult(dieRoll);
                     switch (result)
                     {
                        case "Implant Explodes!":
                           GameEngine.theInGameFeats.AddOne("ExplodeImplant");
                           rightMapItem.IsKilled = true;           // Kill the townsperson counter
                           leftMapItem.IsKilled = true;            // Kill the Alien counter
                           rightMapItem.IsImplantRemovalAttempt = true;
                           break;
                        case "Implant is tighly attached. Try again next turn.":
                           rightMapItem.IsImplantRemovalAttemptThisTurn = true;
                           break;
                        case "Implant is removed but disintegrates.":
                           gi.Statistics.AddOne("NumImplantRemovalsSuccess");
                           rightMapItem.IsImplantRemovalAttempt = true;
                           gi.AddControlled(rightMapItem);
                           break;
                        case "Implant is removed intact! Use as evidence.":
                           GameEngine.theInGameFeats.AddOne("ObtainImplant");
                           gi.Statistics.AddOne("NumImplantRemovalsSuccess");
                           rightMapItem.IsImplantRemovalAttempt = true;
                           leftMapItem.IsImplantHeld = true;
                           gi.AddControlled(rightMapItem);
                           break;
                        default:
                           returnStatus = "reached default with result=" + result;
                           Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(): " + returnStatus);
                           break;
                     }
                  }
                  if (false == CheckForImplantRemovals(gi, ref action))
                  {
                     returnStatus = "Check_ForImplantRemovals() returned false";
                     Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(): " + returnStatus);
                  }
               }
               break;
            case GameAction.SkipTerritory:
               foreach (IMapItem mi in gi.SelectedMapItems)
                  mi.IsImplantRemovalAttemptThisTurn = true;
               if (false == CheckForImplantRemovals(gi, ref action))
               {
                  returnStatus = "Check_ForImplantRemovals() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(SkipTerritory): " + returnStatus);
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateImplantRemoval.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateImplantRemoval.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
   //----------------------------------------------------------------
   class GameStateAlienTakeover : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateAlienTakeover.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateAlienTakeover.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGame:
               if (false == LoadGame(ref gi))
               {
                  returnStatus = "Load_Game() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateAlienTakeover.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateLoadingGameEnd:
               action = GameAction.AlienTakeoversShow; // Show the alien takeovers
               break;
            case GameAction.AlienTakeoversShow: // Handled by EventViewer
               break;
            case GameAction.AlienTakeoversFinish:
               if (false == CheckForEndOfGame(gi, ref action)) // GameStateAlienTakeover.PerformAction(AlienTakeoversFinish) - user selection continue butoom on EventViewerAlienTakeovers panel
               {
                  returnStatus = "CheckFor_EndOfGame() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "CheckFor_AlienTakeovers(): " + returnStatus);
               }
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateAlienTakeover.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateAlienTakeover.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
   //----------------------------------------------------------------
   class GameStateEnded : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         string returnStatus = "OK";
         string key = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.EndGameWin:
            case GameAction.EndGameLose:
               break;
            case GameAction.EndGameShowStats:
               SetCommand(gi, action, GameAction.DieRollActionNone, "e503");
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateEnded.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateEnded.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a="); sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra="); sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e="); sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
   //----------------------------------------------------------------
   class GameStateUnitTest : GameState
   {
      public override string PerformAction(ref IGameInstance gi, ref GameAction action, int dieRoll)
      {
         string returnStatus = "OK";
         GamePhase previousPhase = gi.GamePhase;
         GameAction previousAction = action;
         GameAction previousDieAction = gi.DieRollAction;
         string previousEvent = gi.EventActive;
         switch (action)
         {
            case GameAction.ShowGameFeatsDialog:
            case GameAction.ShowRuleListingDialog:
            case GameAction.ShowEventListingDialog:
            case GameAction.ShowTableListing:
            case GameAction.ShowReportErrorDialog:
            case GameAction.ShowCharacterDescription:
            case GameAction.ShowAboutDialog:
            case GameAction.EndGameShowFeats:
            case GameAction.UpdateShowFeat:
            case GameAction.UpdateMainCanvas:
            case GameAction.UpdateMainCanvasClear:
            case GameAction.UpdateShowTerritoryNames:
            case GameAction.UpdateStatusBar:
            case GameAction.UpdateGameOptions:
            case GameAction.UpdateShowRegion:
            case GameAction.UpdateEventViewerDisplay: // Only change active event
            case GameAction.UpdateNewGameEnd:
            case GameAction.EndGameExit:
               break;
            case GameAction.UpdateEventViewerActive: // Only change active event
               gi.EventDisplayed = gi.EventActive; // next screen to show
               break;
            case GameAction.UpdateRotateStack:
               if (false == RotateStack(gi))
               {
                  returnStatus = "Rotate_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UpdateScatterStack:
               if (false == ScatterStack(gi))
               {
                  returnStatus = "Scatter_Stack() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateSetup.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.RemoveSplashScreen:  // GameStateUnitTest.PerformAction() - Unit Test PerintDiagnosticInfoToLog()
               PrintDiagnosticInfoToLog();
               break;
            case GameAction.UnitTestCommand: // call the unit test's Command() function
               IUnitTest ut = gi.UnitTests[gi.GameTurn];
               if (false == ut.Command(ref gi))
               {
                  returnStatus = "Command() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateUnitTest.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UnitTestNext: // call the unit test's NextTest() function
               IUnitTest ut1 = gi.UnitTests[gi.GameTurn];
               if (false == ut1.NextTest(ref gi))
               {
                  returnStatus = "NextTest() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateUnitTest.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.UnitTestCleanup: // Call the unit test's NextTest() function
               IUnitTest ut2 = gi.UnitTests[gi.GameTurn];
               if (false == ut2.Cleanup(ref gi))
               {
                  returnStatus = "Cleanup() returned false";
                  Logger.Log(LogEnum.LE_ERROR, "GameStateUnitTest.PerformAction(): " + returnStatus);
               }
               break;
            case GameAction.AlienMovementTownsShow:
            case GameAction.GameSetupPlayTownsperson:
               break;
            default:
               returnStatus = "reached default action=" + action.ToString();
               Logger.Log(LogEnum.LE_ERROR, "GameStateUnitTest.PerformAction(): " + returnStatus);
               break;
         }
         StringBuilder sb12 = new StringBuilder();
         if ("OK" != returnStatus)
            sb12.Append("<<<<ERROR2::::::GameStateUnitTest.PerformAction():");
         sb12.Append("===>p=");
         sb12.Append(previousPhase.ToString());
         if (previousPhase != gi.GamePhase)
         { sb12.Append("=>"); sb12.Append(gi.GamePhase.ToString()); }
         sb12.Append(" a=");
         sb12.Append(previousAction.ToString());
         if (previousAction != action)
         { sb12.Append("=>"); sb12.Append(action.ToString()); }
         sb12.Append(" dra=");
         sb12.Append(previousDieAction.ToString());
         if (previousDieAction != gi.DieRollAction)
         { sb12.Append("=>"); sb12.Append(gi.DieRollAction.ToString()); }
         sb12.Append(" e=");
         sb12.Append(previousEvent);
         if (previousEvent != gi.EventActive)
         { sb12.Append("=>"); sb12.Append(gi.EventActive); }
         sb12.Append(" dr="); sb12.Append(dieRoll.ToString());
         if ("OK" == returnStatus)
            Logger.Log(LogEnum.LE_NEXT_ACTION, sb12.ToString());
         else
            Logger.Log(LogEnum.LE_ERROR, sb12.ToString());
         return returnStatus;
      }
   }
}
