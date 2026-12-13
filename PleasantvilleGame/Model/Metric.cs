using Microsoft.Extensions.Primitives;
using PleasantvilleGame;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Shapes;
using Windows.ApplicationModel.Chat;

namespace PleasantvilleGame
{
   //===============================================================
   public class MetricAlienMove : IMetricAlienMove
   {
      public IMapItem MovingMapItem { get; set; }
      public ITerritory TargetTerritory { get; set; }
      public int MetricTotal { get; set; } = 0;
      public int MetricFixStacking { get; set; } = 0; // if over stacking limits, must move one
      public int MetricDenyTown { get; set; } = 0;
      public int MetricObs { get; set; } = 0;
      public int MetricLeaving { get; set; } = 0;
      public int MetricTakeover { get; set; } = 0;
      public int MetricZebulonCenter { get; set; } = 0;
      public int MetricAlienCenter { get; set; } = 0;
      public int MetricTownCenter { get; set; } = 0;
      public int MetricGuard { get; set; } = 0;
      public int MetricGuardZebulon { get; set; } = 0;
      //-----------------------------------------------------------
      public MetricAlienMove(IMapItem movingMi, ITerritory targetT)
      {
         MovingMapItem = movingMi;
         TargetTerritory = targetT;
      }
      //-----------------------------------------------------------
      public void SetLeavingMetric(IStack? startingStack)
      {
         if (null == startingStack)
         {
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\tlllllllllllllllllllllllllSet_LeavingMetric(): mi=" + this.MovingMapItem.Name + " in null(" + this.MovingMapItem.TerritoryStarting.ToString() + ")");
            this.MetricLeaving = 100;
            return;
         }
         bool isAlienMoving = this.MovingMapItem.IsAlien();
         int alienCount = 0;
         int townCount = 0;
         int stunCount = 0;
         int uncontrolledCount = 0;
         foreach (IMapItem mi in startingStack.MapItems)
         {
            if ((true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsSurrendered))  // Unconscious, dead, or surrendered cannot partipate
               continue;
            else if ( (true == mi.IsAlien()) && ("Zebulon" != mi.Name)) // dont count Zebulon
               alienCount++;
            else if (true == mi.IsUncontrolled())
               uncontrolledCount++;
            else if (true == mi.IsControlled)
            {
               if (false == mi.IsStunned)
                  townCount++;
               else
                  stunCount++;
            }
         }
         //---------------------------------------
         bool isMovingMapItemInStack = startingStack.MapItems.Contains(this.MovingMapItem);
         if (false == isMovingMapItemInStack) // Premove - check what happens if this moves from this hex
         {
            if (true == MovingMapItem.IsAlien())
               alienCount++;
            else
               uncontrolledCount++;
         }
         //---------------------------------------
         switch (uncontrolledCount)  
         {
            case 0:
               switch (alienCount)
               {
                  case 0:
                     this.MetricLeaving = 4;  // should never happen
                     break;
                  case 1:
                     this.MetricLeaving = 100; // single alien moving
                     break;
                  default:
                     this.MetricLeaving = 6;
                     break;
               }
               break;
            case 1:
               switch (alienCount)
               {
                  case 0:
                     this.MetricLeaving = 100; // single uncontrolled moving
                     break;
                  case 1:
                     this.MetricLeaving = 3; // leaving place with single alien is bad
                     break;
                  default:
                     this.MetricLeaving = 7;
                     break;
               }
               break;
            case 2:
               switch (alienCount)
               {
                  case 0:
                     this.MetricLeaving = 2; 
                     break;
                  case 1:
                     if( true == isAlienMoving)
                        this.MetricLeaving = 1; // do not want alien moving out of space when two uncontrolled in space
                     else
                        this.MetricLeaving = 15; // if two uncontolled in same territory stack with alien, can move one out
                     break;
                  default:
                     this.MetricLeaving = 7;
                     break;
               }
               break;
            default:
               switch (alienCount)
               {
                  case 0:
                     this.MetricLeaving = 55; // uncontrolled groups like to separate
                     break;
                  case 1:
                     if (true == isAlienMoving)
                        this.MetricLeaving = 0; // do not want alien moving out of space when uncontrolled in space
                     else
                        this.MetricLeaving = 16; // if two uncontolled in same territory stack with alien, can move one out
                     break;
                  default:
                     this.MetricLeaving = 8;
                     break;
               }
               break;
         }
         if (0 < townCount)
            MetricLeaving = Math.Min(125, MetricLeaving + 50);
         if (0 < stunCount)
            MetricLeaving = Math.Max(-25, MetricLeaving - 50);
         Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\tlllllllllllllllllllllllllSet_LeavingMetric():Set_LeavingMetric(): m=" + MetricLeaving.ToString() + " mi=" + this.MovingMapItem.Name + " in " + startingStack.ToString() + " uc=" + uncontrolledCount.ToString() + " ac=" + alienCount.ToString() + " in?=" + isMovingMapItemInStack.ToString());

      }
      public void SetObservationMetric(IStack? targetStack, IStacks stacks)
      {
         double pTotal = 1.0; // probability of observation = 1 - (1-p0)(1-p1)(1-p3).... where p is the probability of observation from that hex
         //----------------------------
         int observerCount = 0;
         int alienCount = 0;
         if (null != targetStack)
         {
            foreach(IMapItem mi in targetStack.MapItems)
            {
               if( (this.MovingMapItem.Name != mi.Name) && (false == mi.IsKnockedout) && (false == mi.IsKilled) && (false == mi.IsSurrendered) )
               {
                  if ( (true == mi.IsUncontrolled()) || (true==mi.IsControlled ) )
                     observerCount++;
                  if ((true == mi.IsAlien()) && ("Zebulon" != mi.Name) )
                     alienCount++;
               }
            }
         }
         //----------------------------
         if (true == MovingMapItem.IsUncontrolled()) // if I move uncontrolled into place with uncontrolled/aliens, one can observer
            observerCount++;
         else if (true == MovingMapItem.IsAlien()) // if I move alien into place with more than one uncontrolled, one can observer
            alienCount++;
         observerCount--;            // unit cannot observer itself
         if (0 == alienCount)        // if no aliens, then two observers are removed from stack
            observerCount--;
         //----------------------------
         foreach (var kvp in TargetTerritory.Observations)
         {
            IStack? stack1 = stacks.Find(kvp.Key);
            if (null == stack1) // might not be a stack in this Territory
               continue;
            if ( (null != targetStack) && (targetStack.Territory.ToString() == stack1.Territory.ToString()))  // if this is the targetstack
            {
               if( 0 < observerCount )
               {
                  pTotal *=  Math.Pow(0.3333333, observerCount); // for each observer above 1, there is 1-4 die roll to observe
                  if (null == targetStack)
                     Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\toooooooooooooooooooooooooSet_ObservationMetric(): m=" + pTotal.ToString("F2") + " mi=" + this.MovingMapItem.ToString() + " observeCount=" + observerCount.ToString() + " in null from " + stack1.ToString());

                  else
                     Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\toooooooooooooooooooooooooSet_ObservationMetric():  m=" + pTotal.ToString("F2") + " mi=" + this.MovingMapItem.ToString() + " observeCount=" + observerCount.ToString() + " in " + targetStack.ToString() + " from " + stack1.ToString());
               }
               continue;
            }
            foreach (IMapItem mi in stack1.MapItems)
            {
               if ((this.MovingMapItem.Name == mi.Name) || (true == mi.IsAlien()) || (true == mi.IsKnockedout) || (true == mi.IsKilled)) // aliens do not observer and cannot observe onself
                  continue;
               pTotal *= (1 - kvp.Value);
               if( null == targetStack)
                  Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\toooooooooooooooooooooooooSet_ObservationMetric(): m=" + pTotal.ToString("F2") + " mi=" + this.MovingMapItem.ToString() + " observer=" + mi.ToString() + " in null from " + stack1.ToString());
               else
                  Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\toooooooooooooooooooooooooSet_ObservationMetric(): m=" + pTotal.ToString("F2") + " mi=" + this.MovingMapItem.ToString() + " observer=" + mi.ToString() + " in " + targetStack.ToString() + " from " + stack1.ToString());
            }
         }
         MetricObs = (int)((100.0) * (pTotal));  // probability of not being observed
      }
      public void SetTakeoverMetric(IStack? targetStack)
      {
         if (null == targetStack) // target stack is null if moving to a place without other mapitems
         {
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\tttttttttttttttttttttttttttSet_TakeoverMetric(): mi=" + this.MovingMapItem.Name + " in null(" + this.TargetTerritory.ToString() + ")");
            this.MetricTakeover = 0; // moving to an empty stack
            return;
         }
         //--------------------------------
         int alienCount = 0;
         int alienCombat = 0;
         int uncontrolledCount = 0;
         int townCount = 0;
         int townCombat = 0;
         int stunCount = 0;
         int waryCombat = 0;
         foreach (IMapItem mi in targetStack.MapItems)
         {
            if ((true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsSurrendered))  // Unconscious, dead, or surrendered cannot partipate
               continue;
            else if ((true == mi.IsAlienUnknown) || (true == mi.IsAlienKnown)) // dont count Zebulon
            {
               alienCount++;
               alienCombat += mi.Combat;
            }
            else if (true == mi.IsUncontrolled())
            {
               uncontrolledCount++;
               if (true == mi.IsWary)
                  waryCombat += mi.Combat;
            }
            else if (true == mi.IsControlled)
            {
               if (true == mi.IsStunned)
                  stunCount++;
               else
               {
                  townCount++;
                  townCombat += mi.Combat;
               }
            }
         }
         //--------------------------------
         bool isMovingMapItemInStack = targetStack.MapItems.Contains(this.MovingMapItem);
         if (false == isMovingMapItemInStack) // Premove - check what happens if this moves to this hex
         {
            if (true == MovingMapItem.IsAlien())
               alienCount++;
            else
               uncontrolledCount++;
         }
         switch (uncontrolledCount)
         {
            case 0:
               switch (alienCount)
               {
                  case 0:
                     this.MetricTakeover = -2; // this should never happen
                     break;
                  case 1:
                     this.MetricTakeover = 1; // one alien by itself
                     break;
                  case 2:
                     this.MetricTakeover = 30; // two aliens stacked together may confused town player - so there is some benifit
                     break;
                  default:
                     this.MetricTakeover = 25; // three aliens stacked together
                     break;
               }
               break;
            case 1:
               switch (alienCount)
               {
                  case 0:
                     this.MetricTakeover = 1;
                     break;
                  case 1:
                     this.MetricTakeover = 100;
                     break;
                  case 2:
                     this.MetricTakeover = 33; 
                     break;
                  default:
                     this.MetricTakeover = 10;
                     break;
               }
               break;
            case 2:
               switch (alienCount)
               {
                  case 0:
                     this.MetricTakeover = 29;
                     break;
                  case 1:
                     this.MetricTakeover = 66;
                     break;
                  case 2:
                     this.MetricTakeover = 94; 
                     break;
                  default:
                     this.MetricTakeover = 98;
                     break;
               }
               break;
            default:
               switch (alienCount)
               {
                  case 0:
                     this.MetricTakeover = 2;
                     break;
                  case 1:
                     this.MetricTakeover = 50;
                     break;
                  case 2:
                     this.MetricTakeover = 93;
                     break;
                  default:
                     this.MetricTakeover = 97;
                     break;
               }
               break;
         }
         //-------------------------------------------------------------
         int metricWaryCombat = 0;
         int metricTownCombat = 0;
         if (0 < townCount)
         {
            int diff = alienCombat - townCombat;
            if (9 < diff)
               metricTownCombat = (30 + Utilities.RandomGenerator.Next(10));
            else if (6 < diff)
               metricTownCombat = (20 + Utilities.RandomGenerator.Next(15));
            else if (3 < diff)
               metricTownCombat = (10 + Utilities.RandomGenerator.Next(20));
            else if (0 < diff)
               metricTownCombat = (0 + Utilities.RandomGenerator.Next(25));
            else if (-1 < diff)
               metricTownCombat = (-20 + Utilities.RandomGenerator.Next(30));
            else if (-3 < diff)
               metricTownCombat = (-40 + Utilities.RandomGenerator.Next(50));
            else if (-6 < diff)
               metricTownCombat = (-50 + Utilities.RandomGenerator.Next(60));
            else if (-9 < diff)
               metricTownCombat = (-60 + Utilities.RandomGenerator.Next(70));
            MetricTakeover += metricTownCombat;
            if (true == MovingMapItem.IsAlienKnown)
               MetricTakeover += Utilities.RandomGenerator.Next(30);
         }
         else
         {
            if ((true == MovingMapItem.IsAlienKnown) && (0 < uncontrolledCount) )
               MetricTakeover += Utilities.RandomGenerator.Next(40);
            if (0 < waryCombat)
            {
               int diff = alienCombat - waryCombat;
               if (9 < diff)
                  metricWaryCombat = (90 + Utilities.RandomGenerator.Next(10));
               else if (6 < diff)
                  metricWaryCombat = (85 + Utilities.RandomGenerator.Next(15));
               else if (3 < diff)
                  metricWaryCombat = (60 + Utilities.RandomGenerator.Next(20));
               else if (0 < diff)
                  metricWaryCombat = (30 + Utilities.RandomGenerator.Next(25));
               else if (-1 < diff)
                  metricWaryCombat = (-20 + Utilities.RandomGenerator.Next(30));
               else if (-3 < diff)
                  metricWaryCombat = (-40 + Utilities.RandomGenerator.Next(50));
               else if (-6 < diff)
                  metricWaryCombat = (-50 + Utilities.RandomGenerator.Next(60));
               else if (-9 < diff)
                  metricWaryCombat = (-60 + Utilities.RandomGenerator.Next(70));
               MetricTakeover += metricWaryCombat;
            }
         }
         if (0 < stunCount)
         {
            MetricTakeover += (60 + Utilities.RandomGenerator.Next(90));
            if (true == MovingMapItem.IsAlien())
               MetricTakeover += Utilities.RandomGenerator.Next(50);
         }
         Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\tttttttttttttttttttttttttttSet_TakeoverMetric(): m=" + MetricTakeover.ToString() + "(" + metricWaryCombat.ToString() + ") MovingMapItem=" + this.MovingMapItem.ToString() + " in " + targetStack.ToString() + " uc=" + uncontrolledCount.ToString() + " ac=" + alienCount.ToString() + " in?=" + isMovingMapItemInStack.ToString());
      }
      public int SetMetricZebulonCenter(CenterPointData cpd, ITerritory starting, ITerritory ending)
      {
         IMapPoint center = cpd.myCenterPointZebulon;
         double xdiffStart = Math.Abs(center.X - starting.CenterPoint.X);
         double ydiffStart = Math.Abs(center.Y - starting.CenterPoint.Y);
         int rawDiffStart = (int)Math.Sqrt(xdiffStart * xdiffStart + ydiffStart * ydiffStart);
         //-------------------------------------------------------
         double xdiffEnd = Math.Abs(center.X - ending.CenterPoint.X);
         double ydiffEnd = Math.Abs(center.Y - ending.CenterPoint.Y);
         int rawDiffEnd = (int)Math.Sqrt(xdiffEnd * xdiffEnd + ydiffEnd * ydiffEnd);
         //-------------------------------------------------------
         int normalizedEnd = 50 - Math.Min(50, (int)(50 * rawDiffEnd / 500));
         int diff = Math.Max(0, (rawDiffEnd - rawDiffStart));
         int normalizedDiff = 50 - Math.Min(50, (int)(50 * diff / 300));
         return (normalizedEnd + normalizedDiff);
      }
      public int SetMetricAlienCenter(CenterPointData cpd, ITerritory starting, ITerritory ending)
      {
         IMapPoint center = cpd.myCenterPointAlien;
         double xdiffStart = Math.Abs(center.X - starting.CenterPoint.X);
         double ydiffStart = Math.Abs(center.Y - starting.CenterPoint.Y);
         int rawDiffStart = (int)Math.Sqrt(xdiffStart * xdiffStart + ydiffStart * ydiffStart);
         //-------------------------------------------------------
         double xdiffEnd = Math.Abs(center.X - ending.CenterPoint.X);
         double ydiffEnd = Math.Abs(center.Y - ending.CenterPoint.Y);
         int rawDiffEnd = (int)Math.Sqrt(xdiffEnd * xdiffEnd + ydiffEnd * ydiffEnd);
         //-------------------------------------------------------
         int diff = Math.Max(-300, (rawDiffEnd - rawDiffStart));
         int normalizedDiff = 50 - Math.Min(50, (int)(50 * diff / 300));
         //-------------------------------------------------------
         int normalizedEnd = 50 - Math.Min(50, (int)(50 * rawDiffEnd / 300));
         //-------------------------------------------------------
         int metric = normalizedEnd + normalizedDiff;
         if (100 < cpd.myAvgDistanceAlien)
            metric -= ((int)cpd.myAvgDistanceAlien - 100);
         if (100 < cpd.myStdDevDistanceAlien)
            metric -= ((int)cpd.myStdDevDistanceAlien - 100);
         int returnVal = Math.Max(-20, metric);
         return returnVal;
      }
      public int SetMetricTownCenter(CenterPointData cpd, ITerritory starting, ITerritory ending)
      {
         IMapPoint center = cpd.myCenterPointTown;
         double xdiffStart = Math.Abs(center.X - starting.CenterPoint.X);
         double ydiffStart = Math.Abs(center.Y - starting.CenterPoint.Y);
         int rawDiffStart = (int)Math.Sqrt(xdiffStart * xdiffStart + ydiffStart * ydiffStart);
         //-------------------------------------------------------
         double xdiffEnd = Math.Abs(center.X - ending.CenterPoint.X);
         double ydiffEnd = Math.Abs(center.Y - ending.CenterPoint.Y);
         int rawDiffEnd = (int)Math.Sqrt(xdiffEnd * xdiffEnd + ydiffEnd * ydiffEnd);
         int normalizedEnd = Math.Min(30, (int)(30 * rawDiffEnd / 300));
         //-------------------------------------------------------
         int diff = Math.Max(-300, (rawDiffEnd-rawDiffStart));
         int normalizedDiff = Math.Min(70, (int)(70 * diff / 300));
         //-------------------------------------------------------
         int metric = normalizedEnd + normalizedDiff;
         if (100 < cpd.myAvgDistanceTown)
            metric -= ((int)cpd.myAvgDistanceTown - 100);
         if (100 < cpd.myStdDevDistanceTown)
            metric -= ((int)cpd.myStdDevDistanceTown - 100);
         int returnVal = Math.Max(-20, metric);
         return returnVal;
      }
      public void SetMetricGuard(IStack? currentStack, IStack? targetStack, IStacks stacks)
      {
         // Determine aliens in the target stack
         // Determine how many town controlled counters can move to target stack - metric goes up the higher the combat value
         // If leaving stack of alien counters, metric goes down
         // If known aliens, metric goes up (liked to group known aliens)
         // if stunned in territory, metric goes up to 80
         // if tied up alien in territory, metric goes up to 50
         bool isStunnedInTerritory = false;
         bool isTiedUpInTerritory = false;
         if ( true == MovingMapItem.IsAlienKnown)
         {
            MetricGuard = 50;
         }
         else if( true == MovingMapItem.IsAlienUnknown)
         {
            MetricGuard = 35;
         }
         else
         {
            MetricGuard = 0;
            return;
         }
         //--------------------------------------------------
         if (null != currentStack)
         {
            foreach (IMapItem mi in currentStack.MapItems)
            {
               if ((true == mi.IsKilled) || (true == mi.IsSurrendered) || (mi.Name == this.MovingMapItem.Name))
                  continue;
               else if ((true == mi.IsAlienUnknown) && ("Zebulon" != mi.Name)) // dont count Zebulon
                  MetricGuard -= 10;
               else if ((true == mi.IsAlienKnown) && ("Zebulon" != mi.Name)) // dont count Zebulon
                  MetricGuard -= 20;
               else if (true == mi.IsWary)
                  MetricGuard -= 40;
            }
         }
         //--------------------------------------------------
         int townCombatInTargetStack = 0;
         IMapItems withinTargetRangeTownPeoples = new MapItems();
         foreach (IStack stack in stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if ((true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsSurrendered) || (true == mi.IsStunned) || (false == mi.IsControlled))  // Unconscious, dead, or surrendered cannot partipate
                  continue;
               if (true == Territory.IsMapItemWithinRange(mi, this.TargetTerritory))
                  withinTargetRangeTownPeoples.Add(mi);
            }
         }
         withinTargetRangeTownPeoples = withinTargetRangeTownPeoples.SortOnCombat();
         int maxCount = Math.Min(3, withinTargetRangeTownPeoples.Count);
         for (int i = 0; i < maxCount; ++i)
         {
            IMapItem? townPerson = withinTargetRangeTownPeoples[i];
            if (null == townPerson)
            {
               Logger.Log(LogEnum.LE_ERROR, "SetMetricGuard(): townPerson=null ... should never happen");
               continue;
            }
            townCombatInTargetStack += townPerson.Combat;
         }
         //--------------------------------------------------
         int alienCombatInTargetStack = 0;
         if (null == targetStack)
         {
            MetricGuard = 0;
         }
         else
         {
            int knownAlienCount = 0;
            int unknownAlienCount = 0;
            foreach (IMapItem mi in targetStack.MapItems)
            {
               if ((true == mi.IsKilled) || (true == mi.IsKnockedout) || (true == mi.IsSurrendered) || (mi.Name == MovingMapItem.Name) )  // Unconscious, dead, or surrendered cannot partipate
                  continue;
               else if (true == mi.IsControlled)
               {
                  if (true == mi.IsStunned)
                  {
                     isStunnedInTerritory = true;
                  }
                  else
                  {
                     townCombatInTargetStack += mi.Combat;
                     MetricGuard += 5;
                  }
               }
               else if ((true == mi.IsAlienUnknown) && ("Zebulon" != mi.Name)) // dont count Zebulon
               {
                  if (true == mi.IsTiedUp)
                  {
                     isTiedUpInTerritory = true;
                  }
                  else
                  {
                     unknownAlienCount++;
                     alienCombatInTargetStack += mi.Combat;
                     MetricGuard += 8;
                  }
               }
               else if ((true == mi.IsAlienKnown) && ("Zebulon" != mi.Name)) // dont count Zebulon
               {
                  if (true == mi.IsTiedUp)
                  {
                     isTiedUpInTerritory = true;
                  }
                  else
                  {
                     knownAlienCount++;
                     alienCombatInTargetStack += mi.Combat;
                     MetricGuard += 16;
                  }
               }
               else if (true == mi.IsWary)
               {
                  MetricGuard += 35;
               }
            }
         }
         if (true == isStunnedInTerritory)
            MetricGuard += 50;
         if (true == isTiedUpInTerritory)
            MetricGuard += 30;
         //--------------------------------------------------
         if (0 < withinTargetRangeTownPeoples.Count)
         {
            if (0 == alienCombatInTargetStack)
               MetricGuard = 0;
            else
               alienCombatInTargetStack += MovingMapItem.Combat;
            MetricGuard += (alienCombatInTargetStack - townCombatInTargetStack);
         }
      }
      public void SetTotalMetric(WeightingFactor wf, CenterPointData cpd, IStacks proposedStacks)
      {
         Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t#############################################SetTotalMetric(): " + this.MovingMapItem.ToString() + " in " + this.MovingMapItem.TerritoryStarting.ToString() );
         //-------------------------------------------------------
         IStack? startingStack = proposedStacks.Find(this.MovingMapItem.TerritoryStarting);
         SetLeavingMetric(startingStack);
         IStack? targetStack = proposedStacks.Find(this.TargetTerritory);
         SetObservationMetric(targetStack, proposedStacks);
         SetTakeoverMetric(targetStack);
         MetricZebulonCenter = SetMetricZebulonCenter(cpd, this.MovingMapItem.TerritoryStarting, TargetTerritory);
         MetricAlienCenter = SetMetricAlienCenter(cpd, this.MovingMapItem.TerritoryStarting, TargetTerritory);
         MetricTownCenter = SetMetricTownCenter(cpd, this.MovingMapItem.TerritoryStarting, TargetTerritory);
         SetMetricGuard(startingStack, targetStack, proposedStacks);
         MetricTotal = MetricFixStacking * wf.myFixStacking 
                     + MetricDenyTown * wf.myDenyTown 
                     + MetricObs * wf.myObs
                     + MetricLeaving * wf.myLeaving
                     + MetricTakeover * wf.myTakeover
                     + MetricZebulonCenter * wf.myZebulon
                     + MetricAlienCenter * wf.myAlienCenter 
                     + MetricTownCenter * wf.myTownCenter 
                     + MetricGuard * wf.myGuard
                     + MetricGuardZebulon * wf.myGuardZebulon;
      }
      public void UpdateTotalMetric(WeightingFactor wf, IStacks proposedStacks)
      {
         IStack? previousStack = proposedStacks.Find(this.MovingMapItem.TerritoryStarting);
         SetLeavingMetric(previousStack);
         IStack? proposedStack = proposedStacks.Find(this.TargetTerritory);
         SetObservationMetric(proposedStack, proposedStacks);
         SetTakeoverMetric(proposedStack);
         SetMetricGuard(previousStack, proposedStack, proposedStacks); 
         MetricTotal = MetricFixStacking * wf.myFixStacking
            + MetricDenyTown * wf.myDenyTown
            + MetricObs * wf.myObs
            + MetricLeaving * wf.myLeaving
            + MetricTakeover * wf.myTakeover
            + MetricZebulonCenter * wf.myZebulon
            + MetricAlienCenter * wf.myAlienCenter
            + MetricTownCenter * wf.myTownCenter
            + MetricGuard * wf.myGuard
            + MetricGuardZebulon * wf.myGuardZebulon;
         if ( (null != previousStack) && (null != proposedStack)  )
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\t\t#############################################UpdateTotalMetric(): " + this.MovingMapItem.ToString() + " in cs=" + previousStack.ToString() + "(" + this.MovingMapItem.TerritoryStarting.ToString() + ") moving to ts=" + proposedStack.ToString());
         else if( (null == previousStack) && (null != proposedStack) )
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\t\t#############################################UpdateTotalMetric(): " + this.MovingMapItem.ToString() + " in cs=null(" + this.MovingMapItem.TerritoryStarting.ToString() + ") moving to ts=" + proposedStack.ToString());
         else if ((null != previousStack) && (null == proposedStack))
            Logger.Log(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL, "\t\t\t\t#############################################UpdateTotalMetric(): " + this.MovingMapItem.ToString() + " in cs=" + previousStack.ToString() + "(" + this.MovingMapItem.TerritoryStarting.ToString() + ") moving to null");

      }
      public String ToString(WeightingFactor wf)
      {
         int s = MetricFixStacking * wf.myFixStacking;
         int d = MetricDenyTown * wf.myDenyTown;
         int o = MetricObs * wf.myObs;
         int l = MetricLeaving * wf.myLeaving;
         int t = MetricTakeover * wf.myTakeover;
         int z = MetricZebulonCenter * wf.myZebulon;
         int ac = MetricAlienCenter * wf.myAlienCenter;
         int tc = MetricTownCenter * wf.myTownCenter;
         int g = MetricGuard * wf.myGuard;
         int zg = MetricGuardZebulon * wf.myGuardZebulon;
         StringBuilder sb = new StringBuilder();
         sb.Append(this.MovingMapItem.Name);
         int count = 25 - this.MovingMapItem.Name.Count();
         for (int i = 0; i < count; i++)
            sb.Append(' ');
         sb.Append(this.MetricTotal.ToString());
         sb.Append("=[S");
         sb.Append(this.MetricFixStacking.ToString());
         sb.Append("(");
         sb.Append(s.ToString());
         sb.Append(")+D");
         sb.Append(this.MetricDenyTown.ToString());
         sb.Append("(");
         sb.Append(d.ToString());
         sb.Append(")+L");
         sb.Append(this.MetricLeaving.ToString());
         sb.Append("(");
         sb.Append(l.ToString());
         sb.Append(")+O");
         sb.Append(this.MetricObs.ToString());
         sb.Append("(");
         sb.Append(o.ToString());
         sb.Append(")+T");
         sb.Append(this.MetricTakeover.ToString());
         sb.Append("(");
         sb.Append(t.ToString());
         sb.Append(")+Z");
         sb.Append(this.MetricZebulonCenter.ToString());
         sb.Append("(");
         sb.Append(z.ToString());
         sb.Append(")+A");
         sb.Append(this.MetricAlienCenter.ToString());
         sb.Append("(");
         sb.Append(ac.ToString());
         sb.Append(")+C");
         sb.Append(this.MetricTownCenter.ToString());
         sb.Append("(");
         sb.Append(tc.ToString());
         sb.Append(")+G");
         sb.Append(this.MetricGuard.ToString());
         sb.Append("(");
         sb.Append(g.ToString());
         sb.Append(")+ZG");
         sb.Append(this.MetricGuardZebulon.ToString());
         sb.Append("(");
         sb.Append(zg.ToString());
         sb.Append(")]......(");
         sb.Append(this.MovingMapItem.TerritoryStarting.ToString());
         sb.Append("->");
         sb.Append(this.TargetTerritory.ToString());
         sb.Append(")");
         return sb.ToString();
      }
   }
   //===============================================================
   public class MetricAlienMoves : IMetricAlienMoves
   {
      private readonly ArrayList myList;
      public MetricAlienMoves() { myList = new ArrayList(); }
      public int Count { get { return myList.Count; } }
      public IMetricAlienMoves Clone()
      {
         IMetricAlienMoves clone = new MetricAlienMoves();
         foreach (IMetricAlienMove metric in myList)
         {
            IMetricAlienMove mam = new MetricAlienMove(metric.MovingMapItem, metric.TargetTerritory);
            mam.MetricTotal = metric.MetricTotal;
            mam.MetricFixStacking = metric.MetricFixStacking;
            mam.MetricDenyTown = metric.MetricDenyTown;
            mam.MetricObs = metric.MetricObs;
            mam.MetricLeaving = metric.MetricLeaving;
            mam.MetricTakeover = metric.MetricTakeover;
            mam.MetricZebulonCenter = metric.MetricZebulonCenter;
            mam.MetricAlienCenter = metric.MetricAlienCenter;
            mam.MetricTownCenter = metric.MetricTownCenter;
            mam.MetricGuard = metric.MetricGuard;
            mam.MetricGuardZebulon = metric.MetricGuardZebulon;
            clone.Add(mam);
         }
         return clone;
      }
      public void Add(IMetricAlienMove metric) { myList.Add(metric); }
      public void Insert(int index, IMetricAlienMove metric) { myList.Insert(index, metric); }
      public void Clear() { myList.Clear(); }
      public bool Contains(IMetricAlienMove metric) { return myList.Contains(metric); }
      public IEnumerator GetEnumerator() { return myList.GetEnumerator(); }
      public int IndexOf(IMetricAlienMove metric) { return myList.IndexOf(metric); }
      public void Remove(IMetricAlienMove metric) { myList.Remove(metric); }
      public IMetricAlienMove? Find(ITerritory t)
      {
         foreach (IMetricAlienMove metric in myList)
            if (metric.TargetTerritory.ToString() == t.ToString()) return metric;
         return null;
      }
      public IMetricAlienMove? RemoveAt(int index)
      {
         if (index < 0 || index >= myList.Count) return null;
         IMetricAlienMove? metric = myList[index] as IMetricAlienMove;
         myList.RemoveAt(index);
         return metric;
      }
      public IMetricAlienMove? this[int index]
      {
         get
         {
            IMetricAlienMove? metric = myList[index] as IMetricAlienMove;
            return metric;
         }
         set { myList[index] = value; }
      }
      public IMetricAlienMoves Shuffle()
      {
         var shuffled = new MetricAlienMoves();
         var rnd = new Random();
         var list = myList.Cast<IMetricAlienMove>().ToList();
         while (list.Count > 0)
         {
            int index = rnd.Next(list.Count);
            shuffled.Add(list[index]);
            list.RemoveAt(index);
         }
         return shuffled;
      }
      public IMetricAlienMoves Sort()
      {
         IMetricAlienMoves sortedMetrics = new MetricAlienMoves();
         foreach (Object o in myList)
         {
            IMetricAlienMove metric1 = (IMetricAlienMove)o;
            bool isInserted = false;
            int index = 0;
            foreach (IMetricAlienMove metric2 in sortedMetrics)
            {
               if (metric2.MetricTotal < metric1.MetricTotal)
               {
                  sortedMetrics.Insert(index, metric1);
                  isInserted = true;
                  break;
               }
               ++index;
            }
            if (false == isInserted) // If not inserted, add to end
               sortedMetrics.Add(metric1);
         }
         return sortedMetrics;
      }
      public override string ToString()
      {
         IMetricAlienMoves moves = this.Sort();
         StringBuilder sb = new StringBuilder();
         foreach (IMetricAlienMove move in moves)
         {
            sb.Append("<");
            sb.Append(move.MovingMapItem.Name);
            sb.Append("=>");
            sb.Append(move.TargetTerritory.ToString());
            sb.Append("(");
            sb.Append(move.MetricTotal.ToString());
            sb.Append(")>");
         }
         return sb.ToString();
      }
      public void UpdateMetrics(WeightingFactor wf, IStacks proposedStacks)
      {
         foreach (IMetricAlienMove mam in this)
            mam.UpdateTotalMetric(wf, proposedStacks);   
      }
   }
}

