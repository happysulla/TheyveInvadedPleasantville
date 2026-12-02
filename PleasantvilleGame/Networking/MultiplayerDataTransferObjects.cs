using System.Collections.Generic;

namespace PleasantvilleGame.Networking
{
   public enum MultiplayerRole
   {
      Unknown = 0,
      Alien = 1,
      Town = 2
   }
   //--------------------------------------------------
   public sealed class SessionDescriptorDataTranferObject
   {
      public string SessionId { get; set; } = string.Empty;
      public string SessionName { get; set; } = string.Empty;
      public string JoinCode { get; set; } = string.Empty;
      public string HostAddress { get; set; } = string.Empty;
      public int HostPort { get; set; }
      public bool IsHost { get; set; }
      public bool IsConnected { get; set; }
      public MultiplayerRole LocalRole { get; set; } = MultiplayerRole.Unknown;
   }
   //--------------------------------------------------
   public sealed class VisibleCounterDataTranferObject
   {
      public string Name { get; set; } = string.Empty;
      public string TopImageName { get; set; } = string.Empty;
      public string BottomImageName { get; set; } = string.Empty;
      public string OverlayImageName { get; set; } = string.Empty;
      public double Zoom { get; set; }
      public bool IsAnimated { get; set; }
      public double LocationX { get; set; }
      public double LocationY { get; set; }
      public string TerritoryName { get; set; } = string.Empty;
      public string TerritorySubname { get; set; } = string.Empty;
      public int Movement { get; set; }
      public int MovementOriginal { get; set; }
      public int MovementUsed { get; set; }
      public int Influence { get; set; }
      public int Combat { get; set; }
      public bool IsMoved { get; set; }
      public bool IsKnockedout { get; set; }
      public bool IsKnockedoutThisTurn { get; set; }
      public bool IsAlienKnownVisible { get; set; }
      public bool IsAlienUnknownVisible { get; set; }
      public bool IsControlledVisible { get; set; }
      public bool IsStunned { get; set; }
      public bool IsStunnedThisTurn { get; set; }
      public bool IsSurrendered { get; set; }
      public bool IsTiedUp { get; set; }
      public bool IsWary { get; set; }
      public bool IsKilled { get; set; }
      public bool IsImplantHeld { get; set; }
      public bool IsImplantRemovalAttempt { get; set; }
      public bool IsInterrogated { get; set; }
      public bool IsSkeptical { get; set; }
      public bool IsMovingThisTurn { get; set; }
      public bool IsConversedThisTurn { get; set; }
      public bool IsInfluencedThisTurn { get; set; }
      public bool IsCombatThisTurn { get; set; }
      public bool IsImplantRemovalAttemptThisTurn { get; set; }
      public bool IsObserveThisTurn { get; set; }
      public bool IsObservedThisTurn { get; set; }
      public bool IsTakenOverThisTurn { get; set; }
      public bool IsSkepticalWhenTurningWaryThisTurn { get; set; }
   }
   //--------------------------------------------------
   public sealed class VisibleGameStateDataTranferObject
   {
      public string GameGuid { get; set; } = string.Empty;
      public string EventActive { get; set; } = string.Empty;
      public string EventDisplayed { get; set; } = string.Empty;
      public string GamePhase { get; set; } = string.Empty;
      public int GameTurn { get; set; }
      public string EndGameReason { get; set; } = string.Empty;
      public int NumTownGuessesForZebulonLocation { get; set; }
      public bool IsAlienAckedRandomMovement { get; set; }
      public List<VisibleCounterDataTranferObject> Counters { get; } = new List<VisibleCounterDataTranferObject>();
   }
   //--------------------------------------------------
   public sealed class HostSessionResultDataTranferObject
   {
      public bool IsSuccess { get; set; }
      public string ErrorMessage { get; set; } = string.Empty;
      public SessionDescriptorDataTranferObject? Session { get; set; }
      public VisibleGameStateDataTranferObject? State { get; set; }
   }
   //--------------------------------------------------
   public sealed class JoinSessionResultDataTranferObject
   {
      public bool IsSuccess { get; set; }
      public string ErrorMessage { get; set; } = string.Empty;
      public SessionDescriptorDataTranferObject? Session { get; set; }
      public VisibleGameStateDataTranferObject? State { get; set; }
   }
   //--------------------------------------------------
   public sealed class SubmitActionResultDataTranferObject
   {
      public bool IsAccepted { get; set; }
      public string ErrorMessage { get; set; } = string.Empty;
      public VisibleGameStateDataTranferObject? State { get; set; }
   }
}
