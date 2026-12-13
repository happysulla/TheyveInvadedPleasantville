using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PleasantvilleGame
{
   public struct WeightingFactor
   {
      public int myFixStacking = 10;
      public int myDenyTown = 10;
      public int myObs = 10;
      public int myLeaving = 10;
      public int myTakeover = 10;
      public int myZebulon = 10;
      public int myAlienCenter = 10;
      public int myTownCenter = 10;
      public int myGuard = 10;
      public int myGuardZebulon = 10;
      public WeightingFactor() { }
      public WeightingFactor(int s, int d, int o, int l, int t, int zc, int ac, int tc, int g, int zg)
      {
         myFixStacking = s;   
         myDenyTown = d;
         myObs = o;
         myLeaving = l;
         myTakeover = t;
         myZebulon = zc;
         myAlienCenter = ac;
         myTownCenter = tc;
         myGuard = g;
         myGuardZebulon = zg;
      }
   }
   //=================================================================
   public struct CenterPointData
   {
      public bool myIsCtorError = false;
      public IMapPoint myCenterPointZebulon;
      public IMapPoint myCenterPointAlien;
      public IMapPoint myCenterPointTown;
      public double myStdDevAlien;
      public double myStdDevTown;
      public CenterPointData(IStacks stacks)
      {
         myCenterPointZebulon = new MapPoint(-1, -1);
         foreach (IStack stack in stacks)
         {
            foreach (IMapItem mi in stack.MapItems)
            {
               if ("Zebulon" == mi.Name) 
               {
                  myCenterPointZebulon = mi.Location;
                  break;
               }
            }
            if ((0 <= myCenterPointZebulon.X) || (0 <= myCenterPointZebulon.Y))
               break;
         }
         bool isAlienError = Territory.GetCenterPointDataAlien(stacks, out myCenterPointAlien, out myStdDevAlien);
         bool isTownError = Territory.GetCenterPointDataControlled(stacks, out myCenterPointTown, out myStdDevTown);
         //-----------------------------------------------
         if ((myCenterPointZebulon.X < 0) || (myCenterPointZebulon.Y < 0))
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_Moves(): myCenterPointZebulon NOT SET");
            myIsCtorError = true;
            return;
         }
         if ( false == isAlienError )
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_Moves(): isAlienError=true");
            myIsCtorError = true;
            return;
         }
         if (false == isTownError)
         {
            Logger.Log(LogEnum.LE_ERROR, "Create_Moves(): isTownError=true");
            myIsCtorError = true;
            return;
         }
      }
      public CenterPointData( IMapPoint cpZebulon, IMapPoint cpAlien, IMapPoint cpTown, double stdDevAlien, double stdDevTown)
      {
         myCenterPointZebulon = cpZebulon;
         myCenterPointAlien = cpAlien;
         myCenterPointTown = cpTown;
         myStdDevAlien = stdDevAlien;
         myStdDevTown = stdDevTown;
      }
   }
   //=================================================================
   public interface IMetricAlienMove
   {
      IMapItem MovingMapItem { get; set; }
      ITerritory TargetTerritory { get; set; }
      int MetricTotal { get; set; }
      int MetricFixStacking { get; set; } // Fix stacking if overstacked with known aliens
      int MetricDenyTown { get; set; } // Deny Town Person access for Controlling
      int MetricObs { get; set; }
      int MetricZebulonCenter { get; set; }
      int MetricAlienCenter { get; set; }
      int MetricTownCenter { get; set; }
      int MetricLeaving { get; set; }
      int MetricTakeover { get; set; }
      int MetricGuard { get; set; }
      int MetricGuardZebulon { get; set; } // form a ring around Zebulon to protect from attack
      void SetObservationMetric(IStack? stack, IStacks stacks);
      void SetLeavingMetric(IStack? stack);
      void SetTakeoverMetric(IStack? stack);
      int SetMetricZebulonCenter(CenterPointData cpd, ITerritory starting, ITerritory ending);
      int SetMetricAlienCenter(CenterPointData cpd, ITerritory starting, ITerritory ending);
      int SetMetricTownCenter(CenterPointData cpd, ITerritory starting, ITerritory ending);
      void SetMetricGuard(IStack? currentStack, IStack? targetStack, IStacks stacks);
      void SetTotalMetric(WeightingFactor wf, CenterPointData cpd, IStacks proposedStacks);
      void UpdateTotalMetric(WeightingFactor wf, IStacks proposedStacks);
      String ToString(WeightingFactor wf);
   }
   public interface IMetricAlienMoves : System.Collections.IEnumerable
   {
      int Count { get; }
      IMetricAlienMoves Clone();
      void Add(IMetricAlienMove metric);
      void Insert(int index, IMetricAlienMove metric);
      void Clear();
      bool Contains(IMetricAlienMove metric);
      int IndexOf(IMetricAlienMove metric);
      void Remove(IMetricAlienMove metric);
      IMetricAlienMove? RemoveAt(int index);
      IMetricAlienMove? this[int index] { get; set; }
      IMetricAlienMoves Shuffle();
      IMetricAlienMoves Sort();
      void UpdateMetrics(WeightingFactor wf, IStacks proposedStacks);
   }
}
