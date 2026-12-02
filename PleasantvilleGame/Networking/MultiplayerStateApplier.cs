using System;

namespace PleasantvilleGame.Networking
{
   public static class MultiplayerStateApplier
   {
      public static bool ApplyVisibleState(IGameInstance gameInstance, VisibleGameStateDataTranferObject state, MultiplayerRole localRole)
      {
         if (gameInstance is null)
         {
            return false;
         }
         gameInstance.Stacks.Clear();
         gameInstance.SelectedStack = null;
         gameInstance.MapItemMoves.Clear();
         gameInstance.Takeovers.Clear();
         gameInstance.ZebulonTerritories.Clear();
         gameInstance.SelectedTerritories.Clear();
         gameInstance.SelectedTerritory = null;
         gameInstance.SelectedMapItems.Clear();
         gameInstance.DeadPeople.Clear();
         gameInstance.RandomMoves.Clear();
         gameInstance.MapItemCombat.Clear();
         if (Guid.TryParse(state.GameGuid, out Guid parsedGuid))
         {
            gameInstance.GameGuid = parsedGuid;
         }
         gameInstance.EventActive = state.EventActive;
         gameInstance.EventDisplayed = state.EventDisplayed;
         gameInstance.GameTurn = state.GameTurn;
         gameInstance.EndGameReason = state.EndGameReason;
         gameInstance.NumTownGuessesForZebulonLocation = state.NumTownGuessesForZebulonLocation;
         gameInstance.IsAlienAckedRandomMovement = state.IsAlienAckedRandomMovement;
         gameInstance.DieRollAction = GameAction.DieRollActionNone;
         if (Enum.TryParse(state.GamePhase, true, out GamePhase parsedPhase))
         {
            gameInstance.GamePhase = parsedPhase;
         }
         foreach (VisibleCounterDataTranferObject counter in state.Counters)
         {
            ITerritory? territory = Territories.theTerritories.Find(counter.TerritoryName, counter.TerritorySubname);
            if (territory is null)
            {
               Logger.Log(LogEnum.LE_ERROR, "ApplyVisibleState(): missing territory for " + counter.Name + " at " + counter.TerritoryName + ":" + counter.TerritorySubname);
               continue;
            }
            MapItem mapItem = new MapItem(counter.Name, counter.Zoom, counter.TopImageName, territory, counter.Movement, counter.Influence, counter.Combat)
            {
               BottomImageName = counter.BottomImageName,
               OverlayImageName = counter.OverlayImageName,
               IsMoved = counter.IsMoved,
               MovementOriginal = counter.MovementOriginal,
               MovementUsed = counter.MovementUsed,
               IsControlled = counter.IsControlledVisible,
               IsAlienKnown = counter.IsAlienKnownVisible,
               IsAlienUnknown = counter.IsAlienUnknownVisible,
               IsImplantHeld = counter.IsImplantHeld,
               IsImplantRemovalAttempt = counter.IsImplantRemovalAttempt,
               IsInterrogated = counter.IsInterrogated,
               IsSkeptical = counter.IsSkeptical,
               IsKnockedout = counter.IsKnockedout,
               IsKnockedoutThisTurn = counter.IsKnockedoutThisTurn,
               IsStunned = counter.IsStunned,
               IsStunnedThisTurn = counter.IsStunnedThisTurn,
               IsSurrendered = counter.IsSurrendered,
               IsTiedUp = counter.IsTiedUp,
               IsWary = counter.IsWary,
               IsKilled = counter.IsKilled,
               IsMovingThisTurn = counter.IsMovingThisTurn,
               IsConversedThisTurn = counter.IsConversedThisTurn,
               IsInfluencedThisTurn = counter.IsInfluencedThisTurn,
               IsCombatThisTurn = counter.IsCombatThisTurn,
               IsImplantRemovalAttemptThisTurn = counter.IsImplantRemovalAttemptThisTurn,
               IsObserveThisTurn = counter.IsObserveThisTurn,
               IsObservedThisTurn = counter.IsObservedThisTurn,
               IsTakenOverThisTurn = counter.IsTakenOverThisTurn,
               IsSkepticalWhenTurningWaryThisTurn = counter.IsSkepticalWhenTurningWaryThisTurn
            };
            mapItem.IsAnimated = counter.IsAnimated;
            mapItem.Location.X = counter.LocationX;
            mapItem.Location.Y = counter.LocationY;
            gameInstance.Stacks.Add(mapItem, territory);
            if (string.Equals(mapItem.Name, "Zebulon", StringComparison.Ordinal))
            {
               gameInstance.Zebulon = mapItem;
            }
         }
         return true;
      }
   }
}
