using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Runtime.Intrinsics.X86;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Windows.Shapes;
using System.Xml.Linq;

namespace PleasantvilleGame
{
   public enum AlienStrategyEnum
   {
      DEFEND_ZEBULON,
      SURROUND_ZEBULON,
      FIENT_ZEBULON,
      KEEP_HIDDEN,
      ATTACK_TOWNSPEOPLE,
      MAX_TAKEOVER
   }
   public class Behavior
   {
      public AlienStrategyEnum StrategyPrimary { set; get; } = AlienStrategyEnum.KEEP_HIDDEN;
      public AlienStrategyEnum StrategySecondary { set; get; } = AlienStrategyEnum.MAX_TAKEOVER;
      public int Risky { set; get; }
      public int Stealthy { set; get; }
   }
   //===============================================================
   public class PlayerAlienComputer : PlayerBase, IPlayerAlien
   {
      public Behavior myBehavior = new Behavior();
      //---------------------------------------------------------------
      public PlayerAlienComputer() : base(true)
      {
         myBehavior.StrategyPrimary = AlienStrategyEnum.KEEP_HIDDEN;
      }
      //===============================================================
      public override bool GetNextState(IGameInstance gi, ref GameAction action)
      {
         string key = gi.EventActive;
         switch (key)
         {
            case "e002":
               gi.EventActive = gi.EventDisplayed = "e003t";
               gi.DieRollAction = GameAction.DieRollActionNone;
               if (false == GetStartingAlienCounters(gi))
               {
                  Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.GetNextState(): GetStartingAlienCounters() returned false");
                  return false;
               }
               break;
            default:
               Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.GetNextState(): unhandled key=" + key);
               return false;
         }
         return true;
      }
      //===============================================================
      public bool ChooseStartingHqArea()
      {
         Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.ChooseStartingHqArea(): not implemented");
         return false;
      }
      public bool GetStartingAlienCounters(IGameInstance gi)
      {
         string startingTownplayer = gi.StartingTownspeople[0];
         if (true == String.IsNullOrEmpty(startingTownplayer))
         {
            Logger.Log(LogEnum.LE_ERROR, "Get_StartingAliens():  gi.PlayerTown.StartingTownspeople[0] is empty");
            return false;
         }
         //---------------------------------
         for (int i = 0; i < 2; i++)
         {
            string startingAlien = "ERROR";
            int count = 1000;
            while (0 < count--)
            {
               int die1 = Utilities.RandomGenerator.Next(0, 5);
               int die2 = Utilities.RandomGenerator.Next(0, 6);
               startingAlien = TableMgr.GetTownspersonName(die1, die2);
               if ("ERROR" == startingAlien)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Get_StartingAlien(): first TableMgr.Get_TownspersonName() returned ERROR for die1=" + die1.ToString() + " die2=" + die2.ToString());
                  return false;
               }
               if (true == startingTownplayer.Contains(startingAlien))
                  continue;
               if (gi.StartingTownspeople[1] == startingAlien)
                  continue;
               break;
            }
            if (count < 0)
            {
               Logger.Log(LogEnum.LE_ERROR, "Get_StartingAlien(): never found aliens");
               return false;
            }
            //---------------------------------
            Logger.Log(LogEnum.LE_SHOW_ALIEN_ADD, "Get_StartingAlien(): Added name=" + startingAlien);
            if (true == String.IsNullOrEmpty(gi.StartingTownspeople[1]))
               gi.StartingTownspeople[1] = startingAlien;
            else
               gi.StartingTownspeople[2] = startingAlien;
         }
         return true;
      }
      public bool BlockRandomMoves(IGameInstance gi)
      {
         gi.IsAlienAckedRandomMovement = true; // computer does not need to see random moves
         // Determine if alien wants to block any movement.
         // If early in game, do not want to block and expose
         // If strategy is PROTECT_ZEBULON and exposed, then block
         // If strategy is to DEFEND_ZEUBLON, block no matter what
         // If late in game, and winning on influence, maybe block to keep winning position.
         // If blocking, remove from Random Moves.
         gi.EventDisplayed = gi.EventActive = "e006t";          // Set next state.
         return true;
      }
      public bool PerformMoves(IGameInstance gi)
      {
         PlayerAlienComputerMoveMgr moveMgr = new PlayerAlienComputerMoveMgr();
         if( false == moveMgr.CreateMoves(gi))
         {
            Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Perform_AlienMoves() returned false");
            return false;
         }
         return true;
      }
      public bool BlockTownMove(ref IMapItemMove mim)
      {
         return true;
      }
      public bool CheckForCombat(IGameInstance gi, IStack stack)
      {
         // Determine if any territories are combat for alien
         // Respond in a time of 1-5 seconds
         // Want to fight Town if behind on Influence and game turn is advance
         // Want to fight Wary townpeople
         IMapItemCombat combat = new MapItemCombat(stack.Territory);
         //--------------------------------
         IMapItems attackers = new MapItems(); // assume attackers are aliens until shown otherwise
         IMapItems defenders = new MapItems();
         IMapItems controlledPeps = new MapItems();
         IMapItems uncontrolledPeps = new MapItems();
         IMapItems aliens = new MapItems();
         IMapItems waryPeps = new MapItems();
         foreach (MapItem mi in stack.MapItems)
         {
            if ((true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsTiedUp) || (true == mi.IsStunned) || (("Zebulon" == mi.Name) && (false == mi.IsAlienKnown)))
               continue;
            if (true == mi.IsControlled)
               controlledPeps.Add(mi);
            else if ((true == mi.IsAlienKnown) || (true == mi.IsAlienUnknown))
               aliens.Add(mi);
            else
            {
               uncontrolledPeps.Add(mi);
               if (true == mi.IsWary) // alien can attack wary people
                  waryPeps.Add(mi);
            }
         }
         if (0 == aliens.Count) // if there is no aliens, town player may be attacking uncontrolled
            return true;
         //--------------------------------
         int alienCombat = 0;
         int unknownAlienCount = 0;
         aliens = aliens.SortOnCombat();
         int maxAlienPeople = Math.Min(3, aliens.Count);
         for (int i = 0; i < maxAlienPeople; i++)
         {
            IMapItem? mi = aliens[i];
            if (null == mi)
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Check_ForCombat(): alien mi=null");
               return false;
            }
            alienCombat += mi.Combat;
            if (true == mi.IsAlienUnknown)
               unknownAlienCount++;
            attackers.Add(mi);
         }
         //--------------------------------
         int townCombat = 0;
         controlledPeps = controlledPeps.SortOnCombat();
         int maxTownPeople = Math.Min(3, controlledPeps.Count);
         for(int i=0; i<maxTownPeople; i++)
         {
            IMapItem? mi = controlledPeps[i];
            if( null == mi )
            {
               Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Check_ForCombat(): town mi=null");
               return false;
            }
            townCombat += mi.Combat;
            defenders.Add(mi);
         }
         Logger.Log(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS, "PlayerAlienComputer.Check_ForCombat(): a=" + attackers.ToString() + "(" + alienCombat.ToString() + ")d=" + defenders.ToString() + "(" + townCombat.ToString() + ")" );
         //-----------------------------------------------------
         double threshold = 0;
         int waryCombat = 0;
         if ( 0 < townCombat )
         {
            int diff = alienCombat - townCombat;
            if (9 < diff)
               threshold = (80 + Utilities.RandomGenerator.Next(10));
            else if (6 < diff)
               threshold = (70 + Utilities.RandomGenerator.Next(15));
            else if (3 < diff)
               threshold = (35 + Utilities.RandomGenerator.Next(20));
            else if (0 < diff)
               threshold = (0 + Utilities.RandomGenerator.Next(25));
            else if (-1 < diff)
               threshold = (-20 + Utilities.RandomGenerator.Next(30));
            else if (-3 < diff)
               threshold = (-40 + Utilities.RandomGenerator.Next(50));
            else if (-6 < diff)
               threshold = (-50 + Utilities.RandomGenerator.Next(60));
            else if (-9 < diff)
               threshold = (-60 + Utilities.RandomGenerator.Next(70));
            Logger.Log(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS, "PlayerAlienComputer.Check_ForCombat(): 1--t=" + threshold.ToString());
            //--------------------------
            int totalInfluence = 0;
            int controlledInfluence = 0;
            foreach (IStack stack1 in gi.Stacks)
            {
               foreach (MapItem mi in stack1.MapItems)
               {
                  if ((true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsStunned) || (true == mi.IsTiedUp))
                     continue;
                  else if (true == mi.IsControlled)
                  {
                     controlledInfluence += mi.Influence;
                     totalInfluence += mi.Influence;
                  }
                  else if (true == mi.IsAlienKnown)
                     totalInfluence += mi.Influence;
                  else if (true == mi.IsAlienUnknown)
                     totalInfluence += mi.Influence;
                  else
                     totalInfluence += mi.Influence;
               }
            }
            int halfInfluence = (int)((double)totalInfluence * 0.5);
            double percentage = (int)(100.0 * controlledInfluence / halfInfluence);
            Logger.Log(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS, "PlayerAlienComputer.Check_ForCombat(): 1/2=" + halfInfluence.ToString() + " %=" + percentage.ToString("F1"));
            //--------------------------
            double turnMultiplier = 0.0;
            if (gi.GameTurn < 8) // once we reach turn 8, the influence factor becomes more relevant. Use exponential cumulative distribution function as a multiplier
               turnMultiplier = 0;
            else
               turnMultiplier =  1.0 - Math.Exp(-1.5 * (gi.GameTurn - 8));
            Logger.Log(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS, "PlayerAlienComputer.Check_ForCombat(): gt=" + gi.GameTurn.ToString() + " x=" + turnMultiplier.ToString("F1"));
            //--------------------------
            // if turn11, muliplier = 0.98
            // if turn8, muliplier = 0.77
            if (gi.GameTurn < 8)
            {
               threshold *= 0.2; // only 20% comes from original caluculation
               threshold += 0.8 * (turnMultiplier * percentage); // 80% comes from influence caluculation
            }
            Logger.Log(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS, "PlayerAlienComputer.Check_ForCombat(): 2--t=" + threshold.ToString());
         }
         else
         {
            waryPeps = waryPeps.SortOnCombat();
            int maxWaryPeople = Math.Min(3, waryPeps.Count);
            for (int i = 0; i < maxWaryPeople; i++)
            {
               IMapItem? mi = waryPeps[i];
               if (null == mi)
               {
                  Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Check_ForCombat(): wary mi=null");
                  return false;
               }
               waryCombat += mi.Combat;
               defenders.Add(mi);
            }
            int diff = alienCombat - waryCombat;
            if (9 < diff)
               threshold = (90 + Utilities.RandomGenerator.Next(10));
            else if (6 < diff)
               threshold = (80 + Utilities.RandomGenerator.Next(20));
            else if (3 < diff)
               threshold = (40 + Utilities.RandomGenerator.Next(20));
            else if (0 < diff)
               threshold = (10 + Utilities.RandomGenerator.Next(25));
            else if (-1 < diff)
               threshold = (-20 + Utilities.RandomGenerator.Next(35));
            else if (-3 < diff)
               threshold = (-40 + Utilities.RandomGenerator.Next(55));
            else if (-6 < diff)
               threshold = (-50 + Utilities.RandomGenerator.Next(65));
            else if (-9 < diff)
               threshold = (-60 + Utilities.RandomGenerator.Next(75));
            Logger.Log(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS, "PlayerAlienComputer.Check_ForCombat(): 3--t=" + threshold.ToString());
         }
         //-----------------------------------------------------
         int randNum = Utilities.RandomGenerator.Next(100);
         Logger.Log(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS, "PlayerAlienComputer.Check_ForCombat(): 3--t=" + threshold.ToString() + " rn=" + randNum.ToString());
         if (randNum < threshold) // initiate combat if random number below threshold
         {
            foreach (IMapItem mi in attackers) // all attackers become visible
            {
               if ( true == mi.IsAlienUnknown)
                  gi.AddKnownAlien(mi);
            }
            IMapItems temp = defenders;
            if ( 0 < townCombat )
            {
               if (alienCombat < townCombat)
               {
                  defenders = attackers;
                  attackers = temp;
               }
            }
            else
            {
               if (alienCombat < waryCombat)
               {
                  defenders = attackers;
                  attackers = temp;
               }
            }
            gi.MapItemCombats.Add(combat);
            Logger.Log(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_ADD, "PlayerAlienComputer.Check_ForCombat(): adding combat=" + combat.ToString());
         }
         return true;
      }
      public bool ShowPossibleTakeover(IGameInstance gi)
      {
         gi.SelectedTerritories.Clear();
         foreach (Stack stack in gi.Stacks)
         {
            if (stack.MapItems.Count < 2)
               continue;
            IMapItems possibleVictims = new MapItems();
            IMapItems knownAliens = new MapItems();
            IMapItems unknownAliens = new MapItems();
            IMapItems stuns = new MapItems();
            foreach (MapItem mi in stack.MapItems)
            {
               if ((true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsSurrendered) || ("Zebulon" == mi.Name))  // Unconscious, dead, or surrendered cannot partipate
                  continue;
               if (true == mi.IsControlled)
               {
                  if (true == mi.IsStunned)
                     stuns.Add(mi);
               }
               else if (true == mi.IsAlienKnown)
               {
                  if (false == mi.IsTiedUp)
                     knownAliens.Add(mi);
               }
               else if (true == mi.IsAlienUnknown)
               {
                  if (false == mi.IsTiedUp)
                     unknownAliens.Add(mi);
               }
               else if (true == mi.IsWary)
               {
                  if (true == mi.IsStunned)
                     possibleVictims.Add(mi);
               }
               else // conscious, unwary, uncontrolled townspeople
               {
                  possibleVictims.Add(mi);
               }
            }
            possibleVictims = possibleVictims.Shuffle();
            unknownAliens = unknownAliens.Shuffle();
            stuns = stuns.Shuffle();
            //----------------------------------------
            int alienCount = knownAliens.Count + unknownAliens.Count;
            int possibleVictimsCount = possibleVictims.Count + stuns.Count;
            if ((0 == possibleVictimsCount) && (1 == alienCount)) // if no victims, then need to have two aliens
               continue;
            if ((possibleVictimsCount < 2) && (0 == alienCount)) // if no aliens, then need to have two possible
               continue;
            if ((possibleVictims.Count < 2) && (0 == alienCount)) // if no aliens, skip spaces that do not have at least two uncontrolled (ignore stuns)
               continue;
            if ((0 == possibleVictimsCount) && (0 == unknownAliens.Count)) // if only known aliens, ignore
               continue;
            gi.SelectedTerritories.Add(stack.Territory);
            //----------------------------------------
            IMapItem? leftMapItem = null;
            IMapItem? rightMapItem = null;
            if (0 == possibleVictimsCount) // no possible takeover, but Townsperson does not know - so need to show - can have up to three known and three unknown
            {
               if ((0 < knownAliens.Count) && (unknownAliens.Count <= knownAliens.Count))
               {
                  int unknownCount = 0;
                  foreach (IMapItem knownAlien in knownAliens)
                  {
                     if (unknownCount == unknownAliens.Count)
                        break;
                     leftMapItem = knownAlien;
                     rightMapItem = unknownAliens[unknownCount];
                     if (null == rightMapItem)
                     {
                        Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): rightMapItem=null for unknownCount=" + unknownCount.ToString());
                        return false;
                     }
                     IMapItemTakeover to = new MapItemTakeover(gi, leftMapItem, rightMapItem);
                     if (true == to.CtorError)
                     {
                        Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): CtorError= true for l=" + leftMapItem.ToString());
                        return false;
                     }
                     gi.Takeovers.Add(to);
                     unknownCount++;
                     Logger.Log(LogEnum.LE_SHOW_TAKEOVERS, "Show_PossibleTakeover(): 1-to=" + to.ToString() + " pv=0 ka=" + knownAliens.Count.ToString() + " ua=" + knownAliens.Count.ToString());
                  }
               }
               else if ((0 < knownAliens.Count) && (knownAliens.Count < unknownAliens.Count))
               {
                  int knownCount = 0;
                  foreach (IMapItem unknownAlien in unknownAliens)
                  {
                     if (knownCount == knownAliens.Count)
                        break;
                     leftMapItem = unknownAlien;
                     rightMapItem = knownAliens[knownCount];
                     if (null == rightMapItem)
                     {
                        Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): rightMapItem=null for knownCount=" + knownCount.ToString());
                        return false;
                     }
                     IMapItemTakeover to = new MapItemTakeover(gi, leftMapItem, rightMapItem);
                     if (true == to.CtorError)
                     {
                        Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): CtorError= true for l=" + leftMapItem.ToString());
                        return false;
                     }
                     gi.Takeovers.Add(to);
                     knownCount++;
                     Logger.Log(LogEnum.LE_SHOW_TAKEOVERS, "Show_PossibleTakeover(): 2-to=" + to.ToString() + " pv=0 ka=" + knownAliens.Count.ToString() + " ua=" + knownAliens.Count.ToString());
                  }
               }
               else // can only have up to three unknown aliens in space - choose two random ones
               {
                  int r1 = Utilities.RandomGenerator.Next(unknownAliens.Count);
                  leftMapItem = unknownAliens[r1];
                  if (null == leftMapItem)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): 1-leftMapItem=null for r1=" + r1.ToString());
                     return false;
                  }
                  int r2 = r1;
                  while (r2 == r1)
                     r2 = Utilities.RandomGenerator.Next(unknownAliens.Count);
                  rightMapItem = unknownAliens[r2];
                  if (null == rightMapItem)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): 1-rightMapItem=null for r2=" + r2.ToString());
                     return false;
                  }
                  IMapItemTakeover to = new MapItemTakeover(gi, leftMapItem, rightMapItem);
                  if (true == to.CtorError)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): CtorError= true for l=" + leftMapItem.ToString());
                     return false;
                  }
                  gi.Takeovers.Add(to);
                  Logger.Log(LogEnum.LE_SHOW_TAKEOVERS, "Show_PossibleTakeover(): 3-to=" + to.ToString() + " pv=0 ka=" + knownAliens.Count.ToString() + " ua=" + knownAliens.Count.ToString());
               }
            }
            else // possible victims
            {
               if (0 < knownAliens.Count) // show known aliens
               {
                  int victimCount = 0;
                  foreach (IMapItem knownAlien in knownAliens)
                  {
                     leftMapItem = knownAlien;
                     if (victimCount == possibleVictimsCount)
                        break;
                     if (victimCount < stuns.Count)
                     {
                        rightMapItem = stuns[victimCount];
                        if (null == rightMapItem)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): rightMapItem=null for stuns=" + victimCount.ToString());
                           return false;
                        }
                        IMapItemTakeover to = new MapItemTakeover(gi, leftMapItem, rightMapItem);
                        if (true == to.CtorError)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): CtorError= true for l=" + leftMapItem.ToString());
                           return false;
                        }
                        gi.Takeovers.Add(to);
                        victimCount++;
                        Logger.Log(LogEnum.LE_SHOW_TAKEOVERS, "Show_PossibleTakeover(): 4-to=" + to.ToString() + " pv=0 ka=" + knownAliens.Count.ToString() + " ua=" + knownAliens.Count.ToString());
                     }
                     else
                     {
                        int indexOffset = victimCount - stuns.Count;
                        rightMapItem = possibleVictims[indexOffset];
                        if (null == rightMapItem)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): rightMapItem=null for indexOffset=" + indexOffset.ToString());
                           return false;
                        }
                        IMapItemTakeover to = new MapItemTakeover(gi, leftMapItem, rightMapItem);
                        if (true == to.CtorError)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): CtorError= true for l=" + leftMapItem.ToString());
                           return false;
                        }
                        gi.Takeovers.Add(to);
                        victimCount++;
                        Logger.Log(LogEnum.LE_SHOW_TAKEOVERS, "Show_PossibleTakeover(): 5-to=" + to.ToString() + " pv=0 ka=" + knownAliens.Count.ToString() + " ua=" + knownAliens.Count.ToString());
                     }
                  }
               }
               else if (0 < unknownAliens.Count) // shown unknown aliens
               {
                  int victimCount = 0;
                  foreach (IMapItem unknownAlien in unknownAliens)
                  {
                     leftMapItem = unknownAlien;
                     if (victimCount == possibleVictimsCount)
                        break;
                     if (victimCount < stuns.Count)
                     {
                        rightMapItem = stuns[victimCount];
                        if (null == rightMapItem)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): rightMapItem=null for stuns=" + victimCount.ToString());
                           return false;
                        }
                        IMapItemTakeover to = new MapItemTakeover(gi, leftMapItem, rightMapItem);
                        if (true == to.CtorError)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): CtorError= true for l=" + leftMapItem.ToString());
                           return false;
                        }
                        gi.Takeovers.Add(to);
                        victimCount++;
                        Logger.Log(LogEnum.LE_SHOW_TAKEOVERS, "Show_PossibleTakeover(): 6-to=" + to.ToString() + " pv=0 ka=" + knownAliens.Count.ToString() + " ua=" + knownAliens.Count.ToString());
                        gi.AddKnownAlien(leftMapItem); // unknown becomes known when taking over a Stunned TP
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_ADD, "Show_PossibleTakeover(): 6-AddKnownAlien() unknown becomes known when taking over stunned -- a=" + leftMapItem.ToString());
                     }
                     else
                     {
                        int indexOffset = victimCount - stuns.Count;
                        rightMapItem = possibleVictims[indexOffset];
                        if (null == rightMapItem)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): rightMapItem=null for indexOffset=" + indexOffset.ToString());
                           return false;
                        }
                        IMapItemTakeover to = new MapItemTakeover(gi, leftMapItem, rightMapItem);
                        if (true == to.CtorError)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): CtorError= true for l=" + leftMapItem.ToString());
                           return false;
                        }
                        gi.Takeovers.Add(to);
                        victimCount++;
                        Logger.Log(LogEnum.LE_SHOW_TAKEOVERS, "Show_PossibleTakeover(): 7-to=" + to.ToString() + " pv=0 ka=" + knownAliens.Count.ToString() + " ua=" + knownAliens.Count.ToString());
                     }
                  }
               }
               else // no aliens in the space - must have two or more uncontrolled (stuns are ignored in this case)
               {
                  int r1 = Utilities.RandomGenerator.Next(possibleVictims.Count);
                  leftMapItem = possibleVictims[r1];
                  if (null == leftMapItem)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): 2-leftMapItem=null for r1=" + r1.ToString());
                     return false;
                  }
                  int r2 = r1;
                  while (r2 == r1)
                     r2 = Utilities.RandomGenerator.Next(possibleVictims.Count);
                  rightMapItem = possibleVictims[r2];
                  if (null == rightMapItem)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): 2-rightMapItem=null for r2=" + r2.ToString());
                     return false;
                  }
                  IMapItemTakeover to = new MapItemTakeover(gi, leftMapItem, rightMapItem);
                  if (true == to.CtorError)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "PlayerAlienComputer.Show_PossibleTakeover(): CtorError= true for l=" + leftMapItem.ToString());
                     return false;
                  }
                  gi.Takeovers.Add(to);
                  Logger.Log(LogEnum.LE_SHOW_TAKEOVERS, "Show_PossibleTakeover(): 8-to=" + to.ToString() + " pv=" + possibleVictims.Count + " ka=" + knownAliens.Count.ToString() + " ua=" + knownAliens.Count.ToString());
               }
            }
         }
         return true;
      }
   }
}
