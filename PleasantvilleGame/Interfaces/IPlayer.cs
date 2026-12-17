using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace PleasantvilleGame
{
   public struct CandidateMove
   {
      public IMapItem myMapItem;
      public ITerritory myDest;
      public int myMetric;
      public CandidateMove(IMapItem mi, ITerritory t)
      {
         myMapItem = mi;
         myDest = t;
         myMetric = 0;
      }
   }
   public interface IPlayer
   {
      bool IsComputer { set; get; }
      bool GetNextState(IGameInstance gi, ref GameAction action);
   }
   public interface IPlayerTown : IPlayer
   {
      bool GetStartingTownCounter(IGameInstance gi, int die1);
      bool BlockRandomMoves(IGameInstance gi);
      bool PerformTownMove(IGameInstance gi, ref GameAction outAction);
      bool InitiateCombat(IGameInstance gi);
   }
   public interface IPlayerAlien : IPlayer
   {
      abstract bool ChooseStartingHqArea();
      bool GetStartingAlienCounters(IGameInstance gi);   
      bool BlockRandomMoves(IGameInstance gi);
      bool PerformMoves(IGameInstance gi);
      bool BlockTownMove(ref IMapItemMove mim);
      bool CheckForCombat(IGameInstance gi, IStack stack);
      bool ShowPossibleTakeover(IGameInstance gi);
   }
}
