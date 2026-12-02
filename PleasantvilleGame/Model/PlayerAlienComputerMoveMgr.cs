using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing.Matching;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms.VisualStyles;
using System.Xml;
using Windows.Foundation;

namespace PleasantvilleGame
{
   public class PlayerAlienComputerMoveMgr
   {
      public const int MAX_CANDIDATE_MOVES = 8;
      public const int MAX_STACKING_COUNT = 3;
      public const int MAX_ALIEN_MOVES = 5;
      public PlayerAlienComputerMoveMgr(){}
      public bool CreateMoves(IGameInstance gi)
      {
         // BEHAVIOR STRATEGIES:
         // --------------------
         // SURROUND_ZEBULON - Zebulon is discovered - Surrond and protect at all costs
         // DEFEND_ZEBULON - tend to move toward Zebulon location to form a protective ring - more likely when Zebulon is discovered
         // FIENT_ZEBULON - Move away from Zebulon to cause Human player to move wrong direction
         // FIND_FRIENDS - Town Person is attacking... Find Friends to form groups
         // ATTACK_TOWNSPEOPLE - Losing on influence. Need to win over controlled townspeople
         // MAX_TAKEOVER - attempt to maximize takeover of uncontrolled
         // =================================
         // Choose 5 counters to be moved.
         // Create a metric:
         //    --- Early Game
         //        *** Out of Range of Controlled
         //        *** Lower Observation Chance
         //        *** Greater Influence
         //        *** Greater Combat
         //        *** Closer to Zebulon
         //        *** Closer to Alien Center
         //        *** Away from Controlled Center
         //    --- Middle Game
         //        *** Takeover Stunned Controlled
         //        *** Free Tied-up Aliens
         //        *** Defensive Stacking
         //        *** Advantage Combats
         //        *** Closer to Zebulon
         //        *** Away from Controlled Townspeople
         //        *** Isolated from Observations 
         //    --- End Game
         //        *** Protect to Zebulon
         //        *** Combats to Win
         //        *** Takeover Stunned Controlled
         //        *** Free Tied-up Aliens
         //        *** Defensive Stacking
         //        *** Advantage Combats
         //        *** Closer to Zebulon
         // Identify who Aliens move to or what uncontrolled move to Aliens
         // Should move away observing units?
         // Pick remaining uncontrolled townspeople to move.
         //    --- Move away from Town controlled units
         //    --- Add deception on what is being taken over
         // NOTES:
         //    --- Do not move an uncontrolled away from an Alien Takeover
         //    --- If an alien cannot get to an area, consider moving the uncontrolled to it
         //    --- Move units away from controlled townsperson
         //-------------------------------------------------------
         IMetricAlienMoves moves = new MetricAlienMoves();
         IStacks newStacks = gi.Stacks.Clone();
         //-------------------------------------------------------
         if (false == AddReduceStackingMoves(newStacks, gi.Zebulon.TerritoryCurrent.CenterPoint, ref moves))
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_Moves(): Add_MoveAwayFromControlledMoves() returned error");
            return false;
         }
         //-------------------------------------------------------
         if (false == AddMoveAwayFromControlledMoves(newStacks, gi.Zebulon.TerritoryCurrent.CenterPoint, ref moves))
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_Moves(): Add_MoveAwayFromControlledMoves() returned error");
            return false;
         }
         //-------------------------------------------------------
         if (false == AddAlienControlledMoves(newStacks, gi.Zebulon.TerritoryCurrent.CenterPoint, ref moves))
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_Moves(): Add_MoveAwayFromControlledMoves() returned error");
            return false;
         }
         //-------------------------------------------------------
         if (false == AddUncontrolledMoves(newStacks, gi.Zebulon.TerritoryCurrent.CenterPoint, ref moves))
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_Moves(): Add_UncontrolledMoves() returned error");
            return false;
         }
         //-------------------------------------------------------
         //if (false == AddCandidatesMovesToStunned(gi, stunnedPeoples, uncontrolledPeoples, myMoves))
         //{
         //   Logger.Log(LogEnum.LE_ERROR, "Add_andidatesMovesToStunned(): MoveUnknownAliens() returned error");
         //   return false;
         //}
         //-------------------------------------------------------
         Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_Moves(): ==================================================");
         foreach (IMetricAlienMove mam in moves)
            Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_MoveAwayFromControlledMoves(): " + mam.ToString());
         IMetricAlienMoves? bestMoves = null;
         if (MAX_CANDIDATE_MOVES <= moves.Count)
         {
            IMetricAlienMoves currentMoves = new MetricAlienMoves();
            List<IMetricAlienMoves> combinations = new List<IMetricAlienMoves>();
            GenerateCombinations(moves, MAX_ALIEN_MOVES, currentMoves, 0, ref combinations); // returns list of all combinations of 5 out of the moves
            bestMoves = FindBestMoves(gi.Stacks, combinations);
         }
         else
         {
            bestMoves = moves;
         }
         if (null == bestMoves)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_Moves(): Find_BestMoves() returned null");
            return false;
         }
         //--------------------------------------------------
         if (true == Logger.theLogLevel[(int)LogEnum.LE_SHOW_ALIEN_MOVE_METRIC])
         {
            Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_Moves(): ==================================================");
            bestMoves = bestMoves.Sort();
            int totalMetric = 0;
            foreach (IMetricAlienMove mam in bestMoves)
            {
               Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_Moves(): " + mam.ToString());
               totalMetric += mam.MetricTotal;
            }
            Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_Moves(): ==================" + totalMetric.ToString() + "=========================");
         }
         foreach(IStack stack in gi.Stacks)
         {
            foreach(IMapItem mi in stack.MapItems)
               mi.TerritoryCurrent = mi.TerritoryStarting;
         }
         //--------------------------------------------------
         IMapItemMoves mapItemMoves = new MapItemMoves();
         foreach (IMetricAlienMove mam in bestMoves)
         {
            IMapItemMove? mim = gi.CreateMapItemMove(mam.MovingMapItem, mam.TargetTerritory);
            if (null == mim)
            {
               Logger.Log(LogEnum.LE_SHOW_MIM, "Create_Moves(): Create_MapItemMove() returned null");
               return false;
            }
            mapItemMoves.Add(mim);
         }
         Logger.Log(LogEnum.LE_SHOW_MIM, "Create_Moves(): mims=" + mapItemMoves.ToString());
         gi.MapItemMoves = mapItemMoves.Shuffle();
         return true;
      }
      //================================================================
      public bool AddReduceStackingMoves(IStacks stacks, IMapPoint mpZebulon, ref IMetricAlienMoves candidateMoves)
      {
         IMapPoint mpCenterControlled = Territory.GetCenterPointControlled(stacks);
         IMapPoint mpCenterAlien = Territory.GetCenterPointAlien(stacks);
         //------------------------------------------
         IStacks overStacks = stacks.Clone();
         foreach (IStack stack in overStacks)
         {
            int alienStackCount = Territory.GetStackingCountKnownAlien(stack);
            int numberToMoveFromStack = alienStackCount - MAX_STACKING_COUNT;
            if( 0 < numberToMoveFromStack)
            {
               IMetricAlienMoves tempMetrics = new MetricAlienMoves();
               IMapItems sortedMapItems = stack.MapItems.Shuffle();
               foreach (IMapItem candidate in sortedMapItems)
               {
                  IMetricAlienMoves alienMoveMetrics = new MetricAlienMoves();
                  if ((true == candidate.IsKnockedout) || (true == candidate.IsTiedUp) || (true == candidate.IsKilled) || ("Zebulon" == candidate.Name)  || (false == candidate.IsAlienKnown))
                     continue;
                  IMapItems closeMapItems = Territory.GetMapItemsOfInterest(stacks, Territories.theTerritories, candidate); // MapItems this mapitem can move to
                  closeMapItems = closeMapItems.Shuffle();
                  foreach (IMapItem closeMapItem in closeMapItems)
                  {
                     if ((true == closeMapItem.IsKnockedout) || (true == closeMapItem.IsTiedUp) || (true == closeMapItem.IsKilled) || ("Zebulon" == closeMapItem.Name) || (true == closeMapItem.IsStunned) || (true == closeMapItem.IsWary) || (true == closeMapItem.IsControlled) || (true == closeMapItem.IsAlien()))
                        continue;
                     if ((true == closeMapItem.IsMovingThisTurn) && (true == candidate.IsMovingThisTurn))
                        continue;
                     if (closeMapItem.TerritoryCurrent.ToString() == candidate.TerritoryCurrent.ToString())
                        continue;
                     IStack? closeMapItemStack = stacks.Find(closeMapItem.TerritoryCurrent);
                     int closeMapItemStackCount = Territory.GetStackingCount(closeMapItemStack, candidate);
                     if (MAX_STACKING_COUNT < closeMapItemStackCount)  // cannot move either map item or would violate stacking problems
                        continue;
                     //------------------------------------------
                     IMetricAlienMove mamCandidateMove = new MetricAlienMove(candidate, closeMapItem.TerritoryCurrent);
                     mamCandidateMove.MetricFixStacking = 300;
                     mamCandidateMove.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
                     //------------------------------------------
                     if (null == closeMapItemStack)
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_ReduceStackingMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "-->" + closeMapItem.Name + " in " + mamCandidateMove.TargetTerritory.ToString());
                     else
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_ReduceStackingMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "-->" + closeMapItem.Name + " closeMapItemStack=" + closeMapItemStack.ToString());
                     alienMoveMetrics.Add(mamCandidateMove);
                  }
                  //------------------------------------------
                  ITerritories territoriesWithinRange = Territory.GetTerritoriesWithinRange(candidate.TerritoryCurrent, candidate.Movement);
                  foreach (Territory t in territoriesWithinRange)
                  {
                     IMetricAlienMove mamCandidateMove = new MetricAlienMove(candidate, t);
                     mamCandidateMove.MetricFixStacking = 300;
                     mamCandidateMove.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
                     alienMoveMetrics.Add(mamCandidateMove);
                  }
                  //------------------------------------------
                  if (false == ChooseBestMoveMetrics(ref stacks, alienMoveMetrics, candidate, ref tempMetrics))
                  {
                     Logger.Log(LogEnum.LE_ERROR, "Add_ReduceStackingMoves(): Choose_BestMoveMetrics() returned false");
                     return false;
                  }
               }
               //==================================
               tempMetrics = tempMetrics.Sort();
               int maxToFind = Math.Min(tempMetrics.Count, numberToMoveFromStack);
               for (int i = 0; i < maxToFind; i++) // only add the necessary number of moves from this stack
               {
                  IMetricAlienMove? mam = tempMetrics[i];
                  if (null == mam)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "Add_ReduceStackingMoves(): mam=null");
                     return false;
                  }
                  candidateMoves.Add(mam);
               }
            }
         }
         return true;
      }
      public bool AddMoveAwayFromControlledMoves(IStacks stacks, IMapPoint mpZebulon, ref IMetricAlienMoves candidateMoves)
      {
         IMapItems townPeoples = new MapItems();
         IMapItems unknowns = new MapItems();
         foreach (IStack stack in stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               bool isAlien = mi.IsAlien();
               if ((true == mi.IsMovingThisTurn) || (true == mi.IsKnockedout) || (true == mi.IsTiedUp) || (true == mi.IsKilled) || ("Zebulon" == mi.Name) || (((true == mi.IsStunned) || (true == mi.IsWary)) && (false == isAlien)))
                  continue;
               else if (true == mi.IsControlled)
                  townPeoples.Add(mi);
               else if ( (true == mi.IsAlienUnknown) || (false == isAlien) )
                  unknowns.Add(mi);
               }
         }
         if ((0 == townPeoples.Count) || (0==unknowns.Count) ) // do nothing
            return true;
         townPeoples = townPeoples.Shuffle();
         //------------------------------------
         IMapItems totalMapItems = new MapItems();
         foreach (IMapItem controlled in townPeoples) 
         {
            IMapItems closeMapItems = Territory.GetMapItemsOfInterest(stacks, Territories.theTerritories, controlled); // MapItems this mapitem can move to
            foreach (IMapItem mi in closeMapItems)
            {
               if( (false == totalMapItems.Contains(mi)) && ("Zebulon" != mi.Name) )
                  totalMapItems.Add(mi);
            }
            if (MAX_CANDIDATE_MOVES < (totalMapItems.Count + candidateMoves.Count) ) // too many mapitems to move away - alien only gets to move 5 people
               return true;
         }
         if (0 == totalMapItems.Count)
            return true;
         totalMapItems = totalMapItems.Shuffle();
         //------------------------------------
         IMapPoint mpCenterControlled = Territory.GetCenterPointControlled(stacks);
         IMapPoint mpCenterAlien = Territory.GetCenterPointAlien(stacks);
         foreach (IMapItem candidate in totalMapItems)
         {
            ITerritories nonOverlappingTerritories = new Territories();
            bool isInitialized = false;
            foreach (IMapItem controlled in townPeoples)
            {
               ITerritories territories = Territory.GetTerritoriesOfInterest(candidate, controlled, false);
               if (false == isInitialized)
               {
                  isInitialized = true;
                  nonOverlappingTerritories = territories;
                  continue;
               }
               nonOverlappingTerritories = territories.And(nonOverlappingTerritories);
            }
            //------------------------------------
            IMetricAlienMoves alienMoveMetrics = new MetricAlienMoves();
            foreach (Territory t in nonOverlappingTerritories)
            {
               IStack? stack = stacks.Find(t);
               int stackCount = Territory.GetStackingCount(stack, candidate);
               if (MAX_STACKING_COUNT < stackCount)
                  continue;
               IMetricAlienMove mam = new MetricAlienMove(candidate, t);
               mam.MetricDenyTown = 100; // this gets added to in SetTotalMetric()
               mam.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
               alienMoveMetrics.Add(mam);
            }
            //------------------------------------
            if (0 < alienMoveMetrics.Count)
            {
               IMetricAlienMoves sortedMetrics = alienMoveMetrics.Sort();
               Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_MoveAwayFromControlledMoves(): SORTED METRICS for candidate=" + candidate.Name + "->" + sortedMetrics.ToString());
               if (0 < sortedMetrics.Count)
               {
                  IMetricAlienMove? mam1 = sortedMetrics[0];
                  if (null == mam1)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "Add_MoveAwayFromControlledMoves(): mam1=null");
                     return false;
                  }
                  candidateMoves.Add(mam1);
                  //-------------------------------
                  mam1.MovingMapItem.IsMovingThisTurn = true;
                  stacks.Remove(mam1.MovingMapItem); // reset stacks to show change
                  stacks.Add(mam1.MovingMapItem, mam1.TargetTerritory);
               }
            }
         }
         if( true == Logger.theLogLevel[(int)LogEnum.LE_SHOW_ALIEN_MOVE_METRIC])
         {
            candidateMoves = candidateMoves.Sort();
            foreach (IMetricAlienMove mam in candidateMoves)
               Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_MoveAwayFromControlledMoves(): " + mam.ToString());
         }
         return true;
      }
      public bool AddAlienControlledMoves(IStacks stacks, IMapPoint mpZebulon, ref IMetricAlienMoves candidateMoves)
      {
         IMapItems aliens = new MapItems();
         IMapItems townPeoples= new MapItems();
         foreach (IStack stack in stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if ((true == mi.IsMovingThisTurn) || (true == mi.IsKnockedout) || (true == mi.IsTiedUp) || (true == mi.IsKilled) || ("Zebulon" == mi.Name) || (true == mi.IsStunned) || (true == mi.IsWary))
                  continue;
               else if (true == mi.IsControlled)
                  townPeoples.Add(mi);
               else if (true == mi.IsAlien())
                  aliens.Add(mi);
            }
         }
         aliens = aliens.Shuffle();
         //------------------------------------------
         IMapPoint mpCenterControlled = Territory.GetCenterPointControlled(stacks);
         IMapPoint mpCenterAlien = Territory.GetCenterPointAlien(stacks);
         //------------------------------------------
         foreach (IMapItem candidate in aliens)
         {
            IMetricAlienMoves alienMoveMetrics = new MetricAlienMoves();
            IMapItems closeMapItems = Territory.GetMapItemsOfInterest(stacks, Territories.theTerritories, candidate); // MapItems this mapitem can move to
            closeMapItems = closeMapItems.Shuffle();
            foreach (IMapItem closeMapItem in closeMapItems)
            {
               if ((true == closeMapItem.IsSurrendered) || (true == closeMapItem.IsKnockedout) || (true == closeMapItem.IsTiedUp) || (true == closeMapItem.IsKilled) || ("Zebulon" == closeMapItem.Name) || (true == closeMapItem.IsStunned) || (true == closeMapItem.IsWary) || (true == closeMapItem.IsControlled) || (true == closeMapItem.IsAlien()))
                  continue;
               if ((true == closeMapItem.IsMovingThisTurn) && (true == candidate.IsMovingThisTurn))
                  continue;
               if (closeMapItem.TerritoryCurrent.ToString() == candidate.TerritoryCurrent.ToString())
                  continue;
               IStack? candidateStack = stacks.Find(candidate.TerritoryCurrent);
               int candidateStackCount = Territory.GetStackingCount(candidateStack, closeMapItem);
               IStack? closeMapItemStack = stacks.Find(closeMapItem.TerritoryCurrent);
               int closeMapItemStackCount = Territory.GetStackingCount(closeMapItemStack, candidate);
               if ((MAX_STACKING_COUNT < candidateStackCount) && (MAX_STACKING_COUNT < closeMapItemStackCount))  // cannot move either map item or would violate stacking problems
                  continue;
               //------------------------------------------
               IMetricAlienMove mamCandidateMove = new MetricAlienMove(candidate, closeMapItem.TerritoryCurrent);
               IMetricAlienMove mamCloseItemMove = new MetricAlienMove(closeMapItem, candidate.TerritoryCurrent);
               bool isCloseMapItemWithinRange = Territory.IsMapItemWithingRange(closeMapItem, candidate.TerritoryCurrent);
               //------------------------------------------
               if ((closeMapItemStackCount <= MAX_STACKING_COUNT) && (false == candidate.IsMovingThisTurn))
                  mamCandidateMove.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
               //------------------------------------------
               if ((candidateStackCount <= MAX_STACKING_COUNT) && (false == closeMapItem.IsMovingThisTurn) && (true == isCloseMapItemWithinRange))
                  mamCloseItemMove.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
               //------------------------------------------
               if (mamCloseItemMove.MetricTotal < mamCandidateMove.MetricTotal)
               {
                  IStack? targetStack = stacks.Find(mamCandidateMove.TargetTerritory);
                  if (null == targetStack)
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_AlienControlledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "-->" + closeMapItem.Name + " in " + mamCandidateMove.TargetTerritory.ToString());
                  else
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_AlienControlledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "-->" + closeMapItem.Name + " targetStack=" + targetStack.ToString());
                  alienMoveMetrics.Add(mamCandidateMove);
               }
               else
               {
                  IStack? targetStack = stacks.Find(mamCloseItemMove.TargetTerritory);
                  if (null == targetStack)
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_AlienControlledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "<--" + closeMapItem.Name + " in " + mamCloseItemMove.TargetTerritory.ToString());
                  else
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_AlienControlledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "<--" + closeMapItem.Name + " targetStack=" + targetStack.ToString());
                  alienMoveMetrics.Add(mamCloseItemMove);
               }
            }
            if (false == ChooseBestMoveMetrics(ref stacks, alienMoveMetrics, candidate, ref candidateMoves))
            {
               Logger.Log(LogEnum.LE_ERROR, "Add_AlienControlledMoves(): Choose_BestMoveMetrics() returned false");
               return false;
            }
         }
         return true;
      }
      public bool AddUncontrolledMoves(IStacks stacks, IMapPoint mpZebulon, ref IMetricAlienMoves candidateMoves)
      {
         IMapItems townPeoples = new MapItems();
         IMapItems uncontrolledPeoples = new MapItems();
         foreach (IStack stack in stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if ((true == mi.IsMovingThisTurn) || (true == mi.IsSurrendered) || (true == mi.IsKnockedout) || (true == mi.IsTiedUp) || (true == mi.IsKilled) || ("Zebulon" == mi.Name) || (true == mi.IsStunned) || (true == mi.IsWary) || (true==mi.IsAlien()) )
                  continue;
               else if (true == mi.IsControlled)
                  townPeoples.Add(mi);
               else if (false == mi.IsControlled)
                  uncontrolledPeoples.Add(mi);
            }
         }
         townPeoples = townPeoples.Shuffle();
         uncontrolledPeoples = uncontrolledPeoples.Shuffle();
         //------------------------------------
         IMapPoint mpCenterControlled = Territory.GetCenterPointControlled(stacks);
         IMapPoint mpCenterAlien = Territory.GetCenterPointAlien(stacks);
         //------------------------------------
         foreach (IMapItem candidate in uncontrolledPeoples)
         {
            IMetricAlienMoves uncontrolledMoveMetrics = new MetricAlienMoves();
            IMapItems closeMapItems = Territory.GetMapItemsOfInterest(stacks, Territories.theTerritories, candidate); // MapItems this mapitem can move to
            closeMapItems = closeMapItems.Shuffle();
            if( 0 == closeMapItems.Count ) // if there is no close mapitems, move it to non-overlapping territory
            {
               ITerritories territoriesOfInterest = new Territories();
               bool isInitialized = false;
               foreach (IMapItem controlled in townPeoples)
               {
                  ITerritories territories = Territory.GetTerritoriesOfInterest(candidate, controlled, false);
                  if (false == isInitialized)
                  {
                     isInitialized = true;
                     territoriesOfInterest = territories;
                     continue;
                  }
                  territoriesOfInterest = territories.And(territoriesOfInterest);
               }
               if( 0 == territoriesOfInterest.Count )  
                  territoriesOfInterest = Territory.GetTerritoriesWithinRange(candidate.TerritoryCurrent, candidate.Movement);
               foreach (Territory t in territoriesOfInterest) // show each territory that this is possible to move to 
               {
                  IStack? stack = stacks.Find(t);
                  int stackCount = Territory.GetStackingCount(stack, candidate);
                  if (MAX_STACKING_COUNT < stackCount)
                     continue;
                  IMetricAlienMove mam = new MetricAlienMove(candidate, t);
                  mam.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
                  uncontrolledMoveMetrics.Add(mam);
               }
            }
            else
            {
               foreach (IMapItem closeMapItem in closeMapItems)
               {
                  if ((true == closeMapItem.IsSurrendered) || (true == closeMapItem.IsKnockedout) || (true == closeMapItem.IsTiedUp) || (true == closeMapItem.IsKilled) || ("Zebulon" == closeMapItem.Name) || (true == closeMapItem.IsStunned) || (true == closeMapItem.IsWary) || (true == closeMapItem.IsControlled))
                     continue;
                  if ((true == closeMapItem.IsMovingThisTurn) && (true == candidate.IsMovingThisTurn))
                     continue;
                  if (closeMapItem.TerritoryCurrent.ToString() == candidate.TerritoryCurrent.ToString())
                     continue;
                  IStack? candidateStack = stacks.Find(candidate.TerritoryCurrent);
                  int candidateStackCount = Territory.GetStackingCount(candidateStack, closeMapItem);
                  IStack? closeMapItemStack = stacks.Find(closeMapItem.TerritoryCurrent);
                  int closeMapItemStackCount = Territory.GetStackingCount(closeMapItemStack, candidate);
                  if ((MAX_STACKING_COUNT < candidateStackCount) && (MAX_STACKING_COUNT < closeMapItemStackCount))  // cannot move either map item or would violate stacking problems
                     continue;
                  //------------------------------------------
                  IMetricAlienMove mamCandidateMove = new MetricAlienMove(candidate, closeMapItem.TerritoryCurrent);
                  IMetricAlienMove mamCloseItemMove = new MetricAlienMove(closeMapItem, candidate.TerritoryCurrent);
                  bool isCloseMapItemWithinRange = Territory.IsMapItemWithingRange(closeMapItem, candidate.TerritoryCurrent);
                  //------------------------------------------
                  if ((closeMapItemStackCount <= MAX_STACKING_COUNT) && (false == candidate.IsMovingThisTurn))
                     mamCandidateMove.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
                  //------------------------------------------
                  if ((candidateStackCount <= MAX_STACKING_COUNT) && (false == closeMapItem.IsMovingThisTurn) && (true == isCloseMapItemWithinRange))
                     mamCloseItemMove.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
                  //------------------------------------------
                  if (mamCloseItemMove.MetricTotal < mamCandidateMove.MetricTotal)
                  {
                     IStack? stack = stacks.Find(mamCandidateMove.TargetTerritory);
                     if (null == stack)
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_UncontrolledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "-->" + closeMapItem.Name + " in " + mamCandidateMove.TargetTerritory.ToString());
                     else
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_UncontrolledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "-->" + closeMapItem.Name + " stack=" + stack.ToString());
                     uncontrolledMoveMetrics.Add(mamCandidateMove);
                  }
                  else
                  {
                     IStack? stack = stacks.Find(mamCloseItemMove.TargetTerritory);
                     if (null == stack)
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_UncontrolledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "<--" + closeMapItem.Name + " in " + mamCloseItemMove.TargetTerritory.ToString());
                     else
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_UncontrolledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "<--" + closeMapItem.Name + " stack=" + stack.ToString());
                     uncontrolledMoveMetrics.Add(mamCloseItemMove);
                  }
               }
            }
            //-------------------------------------------------------------
            if( false == ChooseBestMoveMetrics(ref stacks, uncontrolledMoveMetrics, candidate, ref candidateMoves))
            {
               Logger.Log(LogEnum.LE_ERROR, "Add_UncontrolledMoves(): Choose_BestMoveMetrics() returned false");
               return false;
            }
         }
         return true;
      }
      public bool AddMovesToStunned(IStacks stacks, IMapPoint mpZebulon, IMetricAlienMoves candidateMoves)
      {
         IMapItems aliens = new MapItems();
         IMapItems townPeoples = new MapItems();
         IMapItems uncontrolledPeoples = new MapItems();
         IMapItems stunned = new MapItems();
         foreach (IStack stack in stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if ((true == mi.IsSurrendered) || (true == mi.IsMovingThisTurn) || (true == mi.IsKnockedout) || (true == mi.IsTiedUp) || (true == mi.IsKilled) || ("Zebulon" == mi.Name) || (true == mi.IsStunned) || (true == mi.IsWary))
                  continue;
               else if (true == mi.IsAlien())
                  aliens.Add(mi);
               else if (true == mi.IsControlled)
                  townPeoples.Add(mi);
               else if (true == mi.IsStunned)
                  stunned.Add(mi);
               else if (false == mi.IsTiedUp) // tied up uncontrolled people are ignored
                  uncontrolledPeoples.Add(mi);
            }
         }
         //------------------------------------
         IMapPoint mpCenterControlled = Territory.GetCenterPointControlled(stacks);
         IMapPoint mpCenterAlien = Territory.GetCenterPointAlien(stacks);
         return true;
      }
      public bool CreateZebulonGuardMoves(IStacks stacks, ref IMetricAlienMoves candidateMoves)
      {
         IMapItems aliens = new MapItems();
         foreach (IStack stack in stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if ((true == mi.IsSurrendered) || (true == mi.IsKnockedout) || (true == mi.IsTiedUp) || (true == mi.IsKilled) || ("Zebulon" == mi.Name) || (true == mi.IsStunned) || (true == mi.IsWary))
                  continue;
               else if (true == mi.IsAlien())
                  aliens.Add(mi);
            }
         }
         aliens = aliens.Shuffle();
         //------------------------------------
         IMapItem? zebulon = stacks.FindMapItem("Zebulon");
         if( null == zebulon )
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): zebulon=null");
            return false;
         }
         IStack? zebulonStack = stacks.Find(zebulon.TerritoryCurrent);
         if (null == zebulonStack)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): zebulonStack=null");
            return false;
         }
         ITerritories protectedTerritories = new Territories();
         foreach (String tName in zebulon.TerritoryCurrent.ZebulonGuards)
         {
            ITerritory? t = Territories.theTerritories.Find(tName);
            if (null == t)
            {
               Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): t=null for adjName=" + tName);
               return false;
            }
            protectedTerritories.Add(t);
         }
         //------------------------------------
         IMapPoint mpCenterControlled = Territory.GetCenterPointControlled(stacks);
         IMapPoint mpCenterAlien = Territory.GetCenterPointAlien(stacks);
         //------------------------------------
         foreach (IMapItem candidate in aliens) // move aliens to Zebulon location when possible - then move to adjacent hexes to doors in same building
         {
            if (zebulon.TerritoryCurrent.ToString() == candidate.TerritoryCurrent.ToString())
               continue;
            //------------------------------------
            IMetricAlienMoves alienMoveMetrics = new MetricAlienMoves();
            int zebulonStackingCount = Territory.GetStackingCountAlien(zebulonStack);
            if (zebulonStackingCount < MAX_STACKING_COUNT)
            {
               IMapPath? totalPath = Territory.GetShortestRandomPath(Territories.theTerritories, candidate.TerritoryCurrent, zebulon.TerritoryCurrent, 16);
               if (null == totalPath)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): path=null");
                  return false;
               }
               float numberOfTurnsToReach = (float)totalPath.Territories.Count / (float)candidate.Movement;
               int numberOfTurnsToReachRoundedUp = (int)Math.Ceiling(numberOfTurnsToReach);
               int territoriesToAdd = Math.Min(candidate.Movement, totalPath.Territories.Count);
               IMapPath shortenedPath = new MapPath();
               for (int i = 0; i < territoriesToAdd; ++i)
                  shortenedPath.Territories.Add(totalPath.Territories[i]);
               shortenedPath.Territories.Reverse();
               foreach (ITerritory t in shortenedPath.Territories)
               {
                  IStack? s = stacks.Find(t);
                  if (null == s)
                     break;
                  if (MAX_ALIEN_MOVES <= Territory.GetStackingCountAlien(s))
                     territoriesToAdd--;
               }
               if (0 == totalPath.Territories.Count)
                  continue;
               if (totalPath.Territories.Count < territoriesToAdd)
               {
                  Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): totalPath.Territories.Count= " + totalPath.Territories.Count.ToString() + " territoriesToAdd=" + territoriesToAdd.ToString());
                  return false;
               }
               ITerritory endTerritory = totalPath.Territories[territoriesToAdd - 1];
               //--------------------------------------
               IMetricAlienMove mamZebulonMove = new MetricAlienMove(candidate, endTerritory);
               mamZebulonMove.MetricGuardZebulon = Math.Max(0, 100 - (numberOfTurnsToReachRoundedUp * 15) + candidate.Combat);
               mamZebulonMove.SetTotalMetric(stacks, zebulon.TerritoryCurrent.CenterPoint, mpCenterAlien, mpCenterControlled);
               alienMoveMetrics.Add(mamZebulonMove);
               IStack? stack = stacks.Find(mamZebulonMove.TargetTerritory);
               if (null == stack)
                  Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_ZebulonGuardMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + " in " + mamZebulonMove.TargetTerritory.ToString());
               else
                  Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_ZebulonGuardMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + " stack=" + stack.ToString());
            }
            else
            {
               //------------------------------------
               if (true == protectedTerritories.Contains(candidate.TerritoryCurrent)) // if in protected territory, determine if should move to another adjacent territory to better distribute combats
               {
                  IStack? currentStack = stacks.Find(candidate.TerritoryCurrent);
                  if (null == currentStack)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): currentStack=null for mi=" + candidate.ToString());
                     return false;
                  }
                  if (1 == Territory.GetStackingCountAlien(currentStack))
                     continue;
                  //------------------------------------
                  bool isEmptyStackFound = false;
                  Dictionary<ITerritory, int> stackCombatMappings = new Dictionary<ITerritory, int>();
                  int totalCombatInAllSurroundingTerritory = 0;
                  int mapItemCount = 0;
                  foreach (ITerritory t in protectedTerritories)
                  {
                     IStack? s = stacks.Find(t);
                     if (null == s)
                     {
                        isEmptyStackFound = true;
                        IMetricAlienMove mamZebulonMoveClose = new MetricAlienMove(candidate, t);
                        mamZebulonMoveClose.MetricGuardZebulon = 70 + candidate.Combat;
                        mamZebulonMoveClose.MetricTakeover = 35;
                        mamZebulonMoveClose.SetTotalMetric(stacks, zebulon.TerritoryCurrent.CenterPoint, mpCenterAlien, mpCenterControlled);
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_ZebulonGuardMoves(): eeeeeeeeeeeeeeeeeeeeeeee " + candidate.Name + " in " + t.ToString());
                        alienMoveMetrics.Add(mamZebulonMoveClose);
                     }
                     else
                     {
                        int combatTotal = 0;
                        foreach (IMapItem mi in s.MapItems)
                        {
                           mapItemCount++;
                           combatTotal += mi.Combat;
                        }
                        stackCombatMappings[t] = combatTotal;
                        totalCombatInAllSurroundingTerritory += combatTotal;
                     }
                  }
                  //------------------------------------
                  if (false == isEmptyStackFound)
                  {
                     foreach (KeyValuePair<ITerritory, int> kvp in stackCombatMappings)
                     {
                        IStack? targetStack = stacks.Find(kvp.Key);
                        if (null == targetStack)
                        {
                           Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): targetStack=null for mi=" + candidate.ToString());
                           return false;
                        }
                        if (MAX_STACKING_COUNT <= Territory.GetStackingCountAlien(currentStack))
                           continue;
                        int diffBefore = Math.Abs(kvp.Value - stackCombatMappings[candidate.TerritoryCurrent]);
                        int diffAfter = Math.Abs(kvp.Value + candidate.Combat - (stackCombatMappings[candidate.TerritoryCurrent] - candidate.Combat));
                        if (diffAfter < diffBefore)
                        {
                           IMetricAlienMove mamZebulonMoveClose = new MetricAlienMove(candidate, kvp.Key);
                           mamZebulonMoveClose.MetricGuardZebulon = 70 - (diffBefore - diffAfter);
                           mamZebulonMoveClose.MetricTakeover = 35;
                           mamZebulonMoveClose.SetTotalMetric(stacks, zebulon.TerritoryCurrent.CenterPoint, mpCenterAlien, mpCenterControlled);
                           Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_ZebulonGuardMoves(): mmmmmmmmmmmmmmmmmmmmmmmm " + candidate.Name + " stack=" + targetStack.ToString());
                           alienMoveMetrics.Add(mamZebulonMoveClose);
                        }
                     }
                  }
               }
               else  // if not adjacent and Zebulon Hex has three stacking, move from distant territory to adjacent territory
               {
                  ITerritories targetTerritories = new Territories();
                  foreach (String adjName in zebulon.TerritoryCurrent.Adjacents)
                  {
                     ITerritory? t = Territories.theTerritories.Find(adjName);
                     if (null == t)
                     {
                        Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): t=null for adjName=" + adjName);
                        return false;
                     }
                     IStack? s = stacks.Find(adjName);
                     if (null == s)
                     {
                        targetTerritories.Add(t);
                     }
                     else
                     {
                        int alienStackingCount = Territory.GetStackingCountAlien(s);
                        if (MAX_STACKING_COUNT <= alienStackingCount)
                           continue;
                        targetTerritories.Add(t);
                     }
                  }
                  ITerritories intersectingTerritories = Territory.GetTerritoriesIntersecting(candidate, targetTerritories);
                  if (0 == intersectingTerritories.Count)
                  {
                     IMapPath? totalPath = Territory.GetShortestRandomPath(Territories.theTerritories, candidate.TerritoryCurrent, zebulon.TerritoryCurrent, 16);
                     if (null == totalPath)
                     {
                        Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): path=null");
                        return false;
                     }
                     float numberOfTurnsToReach = (float)totalPath.Territories.Count / (float)candidate.Movement;
                     int numberOfTurnsToReachRoundedUp = (int)Math.Ceiling(numberOfTurnsToReach);
                     int territoriesToAdd = Math.Min(candidate.Movement, totalPath.Territories.Count);
                     IMapPath shortenedPath = new MapPath();
                     for (int i = 0; i < territoriesToAdd; ++i)
                        shortenedPath.Territories.Add(totalPath.Territories[i]);
                     shortenedPath.Territories.Reverse();
                     foreach (ITerritory t in shortenedPath.Territories)
                     {
                        IStack? s = stacks.Find(t);
                        if (null == s)
                           break;
                        int stackingCount = Territory.GetStackingCountAlien(s);
                        if (MAX_STACKING_COUNT <= stackingCount)
                           territoriesToAdd--;
                     }
                     if ( (totalPath.Territories.Count < 2) || (0 == territoriesToAdd) ) // if only the start territory exists or cannot move to any territory without overstacking, skip this move
                        continue;
                     if (totalPath.Territories.Count < territoriesToAdd)
                     {
                        Logger.Log(LogEnum.LE_ERROR, "Create_ZebulonGuardMoves(): candidate=" + candidate.Name + " totalPath.Territories.Count= " + totalPath.Territories.Count.ToString() + " territoriesToAdd=" + territoriesToAdd.ToString());
                        return false;
                     }
                     ITerritory endTerritory = totalPath.Territories[territoriesToAdd - 1];
                     //--------------------------------------
                     IMetricAlienMove mamZebulonMove = new MetricAlienMove(candidate, endTerritory);
                     mamZebulonMove.MetricGuardZebulon = Math.Max(0, 60 - (numberOfTurnsToReachRoundedUp * 15) + candidate.Combat);
                     mamZebulonMove.SetTotalMetric(stacks, zebulon.TerritoryCurrent.CenterPoint, mpCenterAlien, mpCenterControlled);
                     alienMoveMetrics.Add(mamZebulonMove);
                     IStack? stack = stacks.Find(mamZebulonMove.TargetTerritory);
                     if (null == stack)
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_ZebulonGuardMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + " in " + mamZebulonMove.TargetTerritory.ToString());
                     else
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_ZebulonGuardMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + " stack=" + stack.ToString());
                  }
                  else
                  {
                     foreach (ITerritory t in intersectingTerritories)
                     {
                        IMetricAlienMove mamZebulonMove = new MetricAlienMove(candidate, t);
                        mamZebulonMove.MetricTakeover = 35;
                        IStack? stack = stacks.Find(t);
                        if (null != stack)
                        {
                           int alienStackingCount = Territory.GetStackingCountKnownAlien(stack);
                           mamZebulonMove.MetricGuardZebulon = 70 - (alienStackingCount * 10) + candidate.Combat;
                        }
                        else
                        {
                           mamZebulonMove.MetricGuardZebulon = 70 + candidate.Combat;
                        }
                        mamZebulonMove.SetTotalMetric(stacks, zebulon.TerritoryCurrent.CenterPoint, mpCenterAlien, mpCenterControlled);
                        IStack? targetStack = stacks.Find(t);
                        if (null == targetStack)
                           Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_ZebulonGuardMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + " in " + t.ToString());
                        else
                           Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Create_ZebulonGuardMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + " stack=" + targetStack.ToString());
                        alienMoveMetrics.Add(mamZebulonMove);
                     }
                  }
               }
            }
            //------------------------------------
            if (false == ChooseBestMoveMetrics(ref stacks, alienMoveMetrics, candidate, ref candidateMoves))
            {
               Logger.Log(LogEnum.LE_ERROR, "Add_ZebulonGuardMoves(): Choose_BestMoveMetrics() returned false");
               return false;
            }
         }
         return true;
      }
      public bool CreateAlienControlledGuardMoves(IStacks stacks, IMapPoint mpZebulon, ref IMetricAlienMoves candidateMoves)
      {
         IMapItems townPeoples = new MapItems();
         IMapItems aliens = new MapItems();
         IMapItems t = new MapItems();
         foreach (IStack stack in stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if ((true == mi.IsSurrendered) || (true == mi.IsKilled) || ("Zebulon" == mi.Name) || (true == mi.IsWary))
                  continue;
               else if (true == mi.IsAlien())
                  aliens.Add(mi);
               else if (true == mi.IsControlled)
                  townPeoples.Add(mi);
            }
         }
         aliens = aliens.Shuffle();
         townPeoples = townPeoples.Shuffle();
         //------------------------------------------
         IMapPoint mpCenterControlled = Territory.GetCenterPointControlled(stacks);
         IMapPoint mpCenterAlien = Territory.GetCenterPointAlien(stacks);
         //------------------------------------------
         foreach (IMapItem candidate in aliens) // move aliens to Zebulon location when possible - then move to adjacent hexes to doors in same building
         {
            IMetricAlienMoves alienMoveMetrics = new MetricAlienMoves();
            IMapItems closeMapItems = Territory.GetMapItemsOfInterest(stacks, Territories.theTerritories, candidate); // MapItems this mapitem can move to
            IMapItems alienCloseMapItems = new MapItems();
            foreach(IMapItem mi in closeMapItems)
            {
               if (true == mi.IsAlien())
                  alienCloseMapItems.Add(mi);
            }
            foreach (IMapItem alienCloseMapItem in alienCloseMapItems)
            {
               if ( (true == alienCloseMapItem.IsSurrendered) || (true == alienCloseMapItem.IsKilled) || ("Zebulon" == alienCloseMapItem.Name) || (true == alienCloseMapItem.IsStunned) )
                  continue;
               if ((true == alienCloseMapItem.IsMovingThisTurn) && (true == candidate.IsMovingThisTurn))
                  continue;
               if (alienCloseMapItem.TerritoryCurrent.ToString() == candidate.TerritoryCurrent.ToString())
                  continue;
               IStack? candidateStack = stacks.Find(candidate.TerritoryCurrent);
               int candidateStackCount = Territory.GetStackingCountAlien(candidateStack);
               IStack? closeMapItemStack = stacks.Find(alienCloseMapItem.TerritoryCurrent);
               int closeMapItemStackCount = Territory.GetStackingCountAlien(closeMapItemStack);
               if ((MAX_STACKING_COUNT <= candidateStackCount) && (MAX_STACKING_COUNT <= closeMapItemStackCount))  // do not move to stack that is already overfull
                  continue;
               //------------------------------------------
               IMetricAlienMove mamCandidateMove = new MetricAlienMove(candidate, alienCloseMapItem.TerritoryCurrent);
               IMetricAlienMove mamCloseItemMove = new MetricAlienMove(alienCloseMapItem, candidate.TerritoryCurrent);
               bool isCloseMapItemWithinRange = Territory.IsMapItemWithingRange(alienCloseMapItem, candidate.TerritoryCurrent);
               //------------------------------------------
               if ((closeMapItemStackCount <= MAX_STACKING_COUNT) && (false == candidate.IsMovingThisTurn))
                  mamCandidateMove.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
               mamCandidateMove.MetricTownCenter = -mamCandidateMove.MetricTownCenter; // want to be near other Towncontrolled units
               mamCandidateMove.MetricTotal -= 2 * mamCandidateMove.MetricTownCenter;
               //------------------------------------------
               if ((candidateStackCount <= MAX_STACKING_COUNT) && (false == alienCloseMapItem.IsMovingThisTurn) && (true == isCloseMapItemWithinRange))
                  mamCloseItemMove.SetTotalMetric(stacks, mpZebulon, mpCenterAlien, mpCenterControlled);
               mamCloseItemMove.MetricTownCenter = -mamCloseItemMove.MetricTownCenter; // want to be near other Towncontrolled units
               mamCloseItemMove.MetricTotal -= 2 * mamCloseItemMove.MetricTownCenter;
               //------------------------------------------
               if (mamCloseItemMove.MetricTotal < mamCandidateMove.MetricTotal)
               {
                  IStack? targetStack = stacks.Find(mamCandidateMove.TargetTerritory);
                  if (null == targetStack)
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_AlienControlledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "-->" + alienCloseMapItem.Name + " in " + mamCandidateMove.TargetTerritory.ToString());
                  else
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_AlienControlledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "-->" + alienCloseMapItem.Name + " targetStack=" + targetStack.ToString());
                  alienMoveMetrics.Add(mamCandidateMove);
               }
               else
               {
                  IStack? targetStack = stacks.Find(mamCloseItemMove.TargetTerritory);
                  if (null == targetStack)
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_AlienControlledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "<--" + alienCloseMapItem.Name + " in " + mamCloseItemMove.TargetTerritory.ToString());
                  else
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_AlienControlledMoves(): nnnnnnnnnnnnnnnnnnnnnnnn " + candidate.Name + "<--" + alienCloseMapItem.Name + " targetStack=" + targetStack.ToString());
                  alienMoveMetrics.Add(mamCloseItemMove);
               }
            }
            //------------------------------------------------
            if (false == ChooseBestMoveMetrics(ref stacks, alienMoveMetrics, candidate, ref candidateMoves))
            {
               Logger.Log(LogEnum.LE_ERROR, "Add_AlienControlledMoves(): Choose_BestMoveMetrics() returned false");
               return false;
            }
         }
         return true;
      }
      //-----------------------------------------------
      private bool ChooseBestMoveMetrics(ref IStacks stacks, IMetricAlienMoves moveMetrics, IMapItem candidate, ref IMetricAlienMoves candidateMoves)
      {
         if (0 < moveMetrics.Count)
         {
            IMetricAlienMoves sortedMetrics = moveMetrics.Sort();
            Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): >>>>>>>>>>>>>>>>>>>>>>>> candidate=" + candidate.Name + " moveMetrics=" + moveMetrics.ToString());
            if( true == Logger.theLogLevel[(int)LogEnum.LE_SHOW_ALIEN_MOVE_METRIC])
            {
               foreach (IMetricAlienMove mam in sortedMetrics)
               {
                  IStack? stack = stacks.Find(mam.TargetTerritory);
                  if (null == stack)
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): " + mam.ToString());
                  else
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): " + mam.ToString() + " stack=" + stack.ToString());
               }
            }
            //-------------------------------------------------
            foreach(IMetricAlienMove mam in sortedMetrics)
            {
               IStack? stack = stacks.Find(mam.TargetTerritory);
               if (null != stack)
               {
                  if (MAX_STACKING_COUNT < Territory.GetStackingCount(stack, mam.MovingMapItem)) // cannot violate stacking restrictions
                  {
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): mi=" + mam.MovingMapItem.Name + "->" + mam.TargetTerritory.ToString() + "(" + mam.MetricTotal.ToString() + ") dropped due to stacking restrictions");
                     continue;
                  }
               }
               if (candidateMoves.Count < MAX_CANDIDATE_MOVES)
               {
                  Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): aaaaaaaaaaaaaaaaaaaaaaaa " + mam.MovingMapItem.Name + "->" + mam.TargetTerritory.ToString() + "(" + mam.MetricTotal.ToString() + ")");
                  candidateMoves.Add(mam);
                  mam.MovingMapItem.IsMovingThisTurn = true;
                  stacks.Remove(mam.MovingMapItem); // reset stacks to show change
                  stacks.Add(mam.MovingMapItem, mam.TargetTerritory);
               }
               else
               {
                  candidateMoves = candidateMoves.Sort();
                  IMetricAlienMove? lastMetric = candidateMoves[candidateMoves.Count - 1];
                  if (null == lastMetric)
                  {
                     Logger.Log(LogEnum.LE_ERROR, "Choose_BestMoveMetrics(): lastMetric=null");
                     return false;
                  }
                  if (lastMetric.MetricTotal < mam.MetricTotal)
                  {
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): rrrrrrrrrrrrrrrrrrrrrrrr " + lastMetric.MovingMapItem.Name + "->" + lastMetric.TargetTerritory.ToString() + "(" + lastMetric.MetricTotal.ToString() + ") WITH " + mam.MovingMapItem.Name + "->" + mam.TargetTerritory.ToString() + "(" + mam.MetricTotal.ToString() + ")");
                     lastMetric.MovingMapItem.IsMovingThisTurn = false;
                     stacks.Remove(lastMetric.MovingMapItem); // return the last moving mapitem to its original stack
                     stacks.Add(lastMetric.MovingMapItem, lastMetric.MovingMapItem.TerritoryStarting);
                     candidateMoves.Remove(lastMetric);
                     //--------------------------------
                     candidateMoves.UpdateMetrics(stacks);
                     //--------------------------------
                     candidateMoves.Add(mam);
                     mam.MovingMapItem.IsMovingThisTurn = true;
                     stacks.Remove(mam.MovingMapItem);
                     stacks.Add(mam.MovingMapItem, mam.TargetTerritory);
                       if (null == stack)
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): " + mam.ToString());
                     else
                        Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): " + mam.ToString() + " stack=" + stack.ToString());
                  }
                  else
                  {
                     Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Choose_BestMoveMetrics(): iiiiiiiiiiiiiiiiiiiiiiii " + lastMetric.MovingMapItem.Name + "->" + lastMetric.TargetTerritory.ToString() + "(" + lastMetric.MetricTotal.ToString() + ") AND " + mam.MovingMapItem.Name + "->" + mam.TargetTerritory.ToString() + "(" + mam.MetricTotal.ToString() + ")");
                  }
               }
               break; // if make to this point, added the best candidate to the candidatesMove
            }
         }
         return true;
      }
      private IMetricAlienMoves? FindBestMoves(IStacks stacks, List<IMetricAlienMoves> combinations)
      {

         IMetricAlienMoves? bestMoves = null;
         int maxValue = 0;
         foreach (IMetricAlienMoves moveMetrics in combinations)
         {
            IStacks newStacks = stacks.Clone();
            foreach (IMetricAlienMove moveMetric in moveMetrics)  //  move each moving map item to proposed location 
            {
               newStacks.Remove(moveMetric.MovingMapItem);
               newStacks.Add(moveMetric.MovingMapItem, moveMetric.TargetTerritory);
            }
            //-------------------------------------
            foreach (IMetricAlienMove moveMetric in moveMetrics)  // update metrics for each mapitem based on proposed location
               moveMetric.UpdateTotalMetric(newStacks);
            //-------------------------------------
            int tempValue = 0;
            foreach (IMetricAlienMove moveMetric in moveMetrics) // get a sum value of move metrics - if best value, make that the proposed move metrics
               tempValue += moveMetric.MetricTotal;
            if (maxValue < tempValue)
            {
               bestMoves = moveMetrics.Clone();
               Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Find_BestMoves(): ***" + maxValue.ToString() + "->" + tempValue.ToString() + "*** bestMoves=" + bestMoves.ToString());
               foreach (IMetricAlienMove mam in moveMetrics)
                  Logger.Log(LogEnum.LE_SHOW_ALIEN_MOVE_METRIC, "Add_MoveAwayFromControlledMoves(): " + mam.ToString());
               maxValue = tempValue;
            }
         }
         if (null == bestMoves)
         {
            Logger.Log(LogEnum.LE_ERROR, "Find_BestMoves(): bestMoves=null for stacks=" + stacks.ToString() + " combination.Count=" + combinations.Count);
            return null;
         }
         return bestMoves;
      }
      private void GenerateCombinations(IMetricAlienMoves items, int r, IMetricAlienMoves currentMetrics, int depth, ref List<IMetricAlienMoves> combinations)
      {
         if (currentMetrics.Count == r)
         {
            combinations.Add(currentMetrics.Clone());
            return;
         }
         for (int i = depth; i < items.Count; i++)
         {
            IMetricAlienMove? tempMetric = items[i];
            if (null == tempMetric)
            {
               Logger.Log(LogEnum.LE_ERROR, "Generate_Combinations(): item[i]=null");
               return;
            }
            currentMetrics.Add(tempMetric);
            GenerateCombinations(items, r, currentMetrics, i + 1, ref combinations);
            currentMetrics.RemoveAt(currentMetrics.Count - 1);
         }
      }
   }
}
