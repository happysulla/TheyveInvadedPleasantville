namespace PleasantvilleGame.Networking
{
   public static class MultiplayerProtoMapper
   {
      public static PlayerRole ToProtoRole(MultiplayerRole role)
      {
         return role switch
         {
            MultiplayerRole.Alien => PlayerRole.Alien,
            MultiplayerRole.Town => PlayerRole.Town,
            _ => PlayerRole.Unspecified
         };
      }
      //--------------------------------------------------------------------
      public static MultiplayerRole ToDataTranferObjectRole(PlayerRole role)
      {
         return role switch
         {
            PlayerRole.Alien => MultiplayerRole.Alien,
            PlayerRole.Town => MultiplayerRole.Town,
            _ => MultiplayerRole.Unknown
         };
      }
      //--------------------------------------------------------------------
      public static SessionDescriptor ToProto(SessionDescriptorDataTranferObject dto)
      {
         return new SessionDescriptor
         {
            SessionId = dto.SessionId,
            SessionName = dto.SessionName,
            JoinCode = dto.JoinCode,
            HostAddress = dto.HostAddress,
            HostPort = dto.HostPort,
            IsHost = dto.IsHost,
            IsConnected = dto.IsConnected,
            LocalRole = ToProtoRole(dto.LocalRole)
         };
      }
      //--------------------------------------------------------------------
      public static SessionDescriptorDataTranferObject ToDataTranferObject(SessionDescriptor proto)
      {
         return new SessionDescriptorDataTranferObject
         {
            SessionId = proto.SessionId,
            SessionName = proto.SessionName,
            JoinCode = proto.JoinCode,
            HostAddress = proto.HostAddress,
            HostPort = proto.HostPort,
            IsHost = proto.IsHost,
            IsConnected = proto.IsConnected,
            LocalRole = ToDataTranferObjectRole(proto.LocalRole)
         };
      }
      //--------------------------------------------------------------------
      public static VisibleGameState ToProto(VisibleGameStateDataTranferObject dto)
      {
         VisibleGameState state = new VisibleGameState
         {
            GameGuid = dto.GameGuid,
            EventActive = dto.EventActive,
            EventDisplayed = dto.EventDisplayed,
            GamePhase = dto.GamePhase,
            GameTurn = dto.GameTurn,
            EndGameReason = dto.EndGameReason,
            NumTownGuessesForZebulonLocation = dto.NumTownGuessesForZebulonLocation,
            IsAlienAckedRandomMovement = dto.IsAlienAckedRandomMovement
         };
         //-------------------------------------
         foreach (VisibleCounterDataTranferObject counter in dto.Counters)
         {
            state.Counters.Add(new VisibleCounter
            {
               Name = counter.Name,
               TopImageName = counter.TopImageName,
               BottomImageName = counter.BottomImageName,
               OverlayImageName = counter.OverlayImageName,
               Zoom = counter.Zoom,
               IsAnimated = counter.IsAnimated,
               LocationX = counter.LocationX,
               LocationY = counter.LocationY,
               TerritoryName = counter.TerritoryName,
               TerritorySubname = counter.TerritorySubname,
               Movement = counter.Movement,
               MovementOriginal = counter.MovementOriginal,
               MovementUsed = counter.MovementUsed,
               Influence = counter.Influence,
               Combat = counter.Combat,
               IsMoved = counter.IsMoved,
               IsKnockedout = counter.IsKnockedout,
               IsKnockedoutThisTurn = counter.IsKnockedoutThisTurn,
               IsControlledVisible = counter.IsControlledVisible,
               IsAlienKnownVisible = counter.IsAlienKnownVisible,
               IsAlienUnknownVisible = counter.IsAlienUnknownVisible,
               IsStunned = counter.IsStunned,
               IsStunnedThisTurn = counter.IsStunnedThisTurn,
               IsSurrendered = counter.IsSurrendered,
               IsTiedUp = counter.IsTiedUp,
               IsWary = counter.IsWary,
               IsKilled = counter.IsKilled,
               IsImplantHeld = counter.IsImplantHeld,
               IsImplantRemovalAttempt = counter.IsImplantRemovalAttempt,
               IsInterrogated = counter.IsInterrogated,
               IsSkeptical = counter.IsSkeptical,
               IsMovingThisTurn = counter.IsMovingThisTurn,
               IsConversedThisTurn = counter.IsConversedThisTurn,
               IsInfluencedThisTurn = counter.IsInfluencedThisTurn,
               IsCombatThisTurn = counter.IsCombatThisTurn,
               IsImplantRemovalAttemptThisTurn = counter.IsImplantRemovalAttemptThisTurn,
               IsObserveThisTurn = counter.IsObserveThisTurn,
               IsObservedThisTurn = counter.IsObservedThisTurn,
               IsTakenOverThisTurn = counter.IsTakenOverThisTurn,
               IsSkepticalWhenTurningWaryThisTurn = counter.IsSkepticalWhenTurningWaryThisTurn
            });
         }
         return state;
      }
      //--------------------------------------------------------------------
      public static VisibleGameStateDataTranferObject ToDataTranferObject(VisibleGameState proto)
      {
         VisibleGameStateDataTranferObject dto = new VisibleGameStateDataTranferObject
         {
            GameGuid = proto.GameGuid,
            EventActive = proto.EventActive,
            EventDisplayed = proto.EventDisplayed,
            GamePhase = proto.GamePhase,
            GameTurn = proto.GameTurn,
            EndGameReason = proto.EndGameReason,
            NumTownGuessesForZebulonLocation = proto.NumTownGuessesForZebulonLocation,
            IsAlienAckedRandomMovement = proto.IsAlienAckedRandomMovement
         };
         //-------------------------------------
         foreach (VisibleCounter counter in proto.Counters)
         {
            dto.Counters.Add(new VisibleCounterDataTranferObject
            {
               Name = counter.Name,
               TopImageName = counter.TopImageName,
               BottomImageName = counter.BottomImageName,
               OverlayImageName = counter.OverlayImageName,
               Zoom = counter.Zoom,
               IsAnimated = counter.IsAnimated,
               LocationX = counter.LocationX,
               LocationY = counter.LocationY,
               TerritoryName = counter.TerritoryName,
               TerritorySubname = counter.TerritorySubname,
               Movement = counter.Movement,
               MovementOriginal = counter.MovementOriginal,
               MovementUsed = counter.MovementUsed,
               Influence = counter.Influence,
               Combat = counter.Combat,
               IsMoved = counter.IsMoved,
               IsKnockedout = counter.IsKnockedout,
               IsKnockedoutThisTurn = counter.IsKnockedoutThisTurn,
               IsControlledVisible = counter.IsControlledVisible,
               IsAlienKnownVisible = counter.IsAlienKnownVisible,
               IsAlienUnknownVisible = counter.IsAlienUnknownVisible,
               IsStunned = counter.IsStunned,
               IsStunnedThisTurn = counter.IsStunnedThisTurn,
               IsSurrendered = counter.IsSurrendered,
               IsTiedUp = counter.IsTiedUp,
               IsWary = counter.IsWary,
               IsKilled = counter.IsKilled,
               IsImplantHeld = counter.IsImplantHeld,
               IsImplantRemovalAttempt = counter.IsImplantRemovalAttempt,
               IsInterrogated = counter.IsInterrogated,
               IsSkeptical = counter.IsSkeptical,
               IsMovingThisTurn = counter.IsMovingThisTurn,
               IsConversedThisTurn = counter.IsConversedThisTurn,
               IsInfluencedThisTurn = counter.IsInfluencedThisTurn,
               IsCombatThisTurn = counter.IsCombatThisTurn,
               IsImplantRemovalAttemptThisTurn = counter.IsImplantRemovalAttemptThisTurn,
               IsObserveThisTurn = counter.IsObserveThisTurn,
               IsObservedThisTurn = counter.IsObservedThisTurn,
               IsTakenOverThisTurn = counter.IsTakenOverThisTurn,
               IsSkepticalWhenTurningWaryThisTurn = counter.IsSkepticalWhenTurningWaryThisTurn
            });
         }
         return dto;
      }
   }
}
