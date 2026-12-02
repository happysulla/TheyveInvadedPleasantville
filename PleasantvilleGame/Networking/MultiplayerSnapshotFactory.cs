using System;

namespace PleasantvilleGame.Networking
{
   public static class MultiplayerSnapshotFactory
   {
      public static VisibleGameStateDataTranferObject CreateVisibleState(IGameInstance gameInstance, MultiplayerRole role)
      {
         VisibleGameStateDataTranferObject dto = new VisibleGameStateDataTranferObject
         {
            GameGuid = gameInstance.GameGuid.ToString(),
            EventActive = gameInstance.EventActive,
            EventDisplayed = gameInstance.EventDisplayed,
            GamePhase = gameInstance.GamePhase.ToString(),
            GameTurn = gameInstance.GameTurn,
            EndGameReason = gameInstance.EndGameReason,
            NumTownGuessesForZebulonLocation = gameInstance.NumTownGuessesForZebulonLocation,
            IsAlienAckedRandomMovement = gameInstance.IsAlienAckedRandomMovement,
         };
         foreach (IStack stack in gameInstance.Stacks)
         {
            foreach (IMapItem mapItem in stack.MapItems)
            {
               dto.Counters.Add(CreateVisibleCounter(mapItem, role));
            }
         }
         return dto;
      }

      private static VisibleCounterDataTranferObject CreateVisibleCounter(IMapItem mapItem, MultiplayerRole role)
      {
         bool isAlienUnknownVisible = MultiplayerRole.Alien == role && mapItem.IsAlienUnknown;
         return new VisibleCounterDataTranferObject
         {
            Name = mapItem.Name,
            TopImageName = mapItem.TopImageName,
            BottomImageName = mapItem.BottomImageName,
            OverlayImageName = mapItem.OverlayImageName,
            Zoom = mapItem.Zoom,
            IsAnimated = mapItem.IsAnimated,
            LocationX = mapItem.Location.X,
            LocationY = mapItem.Location.Y,
            TerritoryName = mapItem.TerritoryCurrent.Name,
            TerritorySubname = mapItem.TerritoryCurrent.Subname,
            Movement = mapItem.Movement,
            MovementOriginal = mapItem.MovementOriginal,
            MovementUsed = mapItem.MovementUsed,
            Influence = mapItem.Influence,
            Combat = mapItem.Combat,
            IsMoved = mapItem.IsMoved,
            IsKnockedout = mapItem.IsKnockedout,
            IsKnockedoutThisTurn = mapItem.IsKnockedoutThisTurn,
            IsControlledVisible = mapItem.IsControlled,
            IsAlienKnownVisible = mapItem.IsAlienKnown,
            IsAlienUnknownVisible = isAlienUnknownVisible,
            IsStunned = mapItem.IsStunned,
            IsStunnedThisTurn = mapItem.IsStunnedThisTurn,
            IsSurrendered = mapItem.IsSurrendered,
            IsTiedUp = mapItem.IsTiedUp,
            IsWary = mapItem.IsWary,
            IsKilled = mapItem.IsKilled,
            IsImplantHeld = mapItem.IsImplantHeld,
            IsImplantRemovalAttempt = mapItem.IsImplantRemovalAttempt,
            IsInterrogated = mapItem.IsInterrogated,
            IsSkeptical = mapItem.IsSkeptical,
            IsMovingThisTurn = mapItem.IsMovingThisTurn,
            IsConversedThisTurn = mapItem.IsConversedThisTurn,
            IsInfluencedThisTurn = mapItem.IsInfluencedThisTurn,
            IsCombatThisTurn = mapItem.IsCombatThisTurn,
            IsImplantRemovalAttemptThisTurn = mapItem.IsImplantRemovalAttemptThisTurn,
            IsObserveThisTurn = mapItem.IsObserveThisTurn,
            IsObservedThisTurn = mapItem.IsObservedThisTurn,
            IsTakenOverThisTurn = mapItem.IsTakenOverThisTurn,
            IsSkepticalWhenTurningWaryThisTurn = mapItem.IsSkepticalWhenTurningWaryThisTurn
         };
      }
   }
}
