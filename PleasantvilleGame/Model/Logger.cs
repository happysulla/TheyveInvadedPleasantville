using System;
using System.IO;
using System.Threading;

namespace PleasantvilleGame
{
   public enum LogEnum
   {
      LE_ERROR,
      LE_SHOW_UNIT_TEST,
      LE_GAME_INIT,
      LE_GAME_INIT_VERSION,
      LE_GAME_INIT_LOAD,
      LE_SHOW_SCREEN_SIZE,
      LE_GAME_END,
      LE_GAME_END_CHECK,
      LE_NEXT_ACTION,
      LE_VIEW_UPDATE_WINDOW,
      LE_SHOW_RESET_PHASE,
      LE_RESET_ROLL_STATE,
      //-------------
      LE_SHOW_ALIEN_ADD,
      LE_SHOW_TOWNS_ADD,
      LE_SHOW_WARY_ADD,
      LE_SHOW_SKEPTICAL_ADD,
      //-------------
      LE_SHOW_RANDOM_MOVE,
      LE_SHOW_TOWN_MOVE,
      LE_SHOW_ALIEN_MOVE,
      //-------------
      LE_UNDO_COMMAND,
      LE_MOVE_STACKING,
      LE_MOVE_COUNT,
      LE_MOVE_KIA_RESULTS,
      LE_SHOW_STACK_ADD,
      LE_SHOW_STACK_DEL,
      LE_SHOW_STACK_VIEW,
      LE_SHOW_MAIN_CLEAR,
      LE_SHOW_ENTERED_HEX,
      LE_SHOW_BUTTON_MOVE,
      LE_SHOW_ROLL_STATE,
      LE_SHOW_ROLL_RESET,
      LE_SHOW_DICE_MOVING,
      LE_SHOW_UPLOAD_GAME,
      LE_SHOW_VP_TOTAL,
      LE_SHOW_TERRITORIES,
      LE_SHOW_TERRITORY_ITERATION,
      //-------------
      LE_SHOW_MIM,
      LE_SHOW_MIM_ADD,
      LE_SHOW_MIM_CLEAR,
      LE_SHOW_MIM_MOVING_COUNT,
      LE_SHOW_MIM_BEST_PATH,
      LE_MIM_RETURN_TO_START,
      LE_SHOW_MIM_PATH_REDUCE,
      //-------------
      LE_SHOW_UNCONTROLLED,
      LE_SHOW_CONTROLLED,
      LE_SHOW_UNKNOWN_ALIEN,
      LE_SHOW_KNOWN_ALIEN,
      //-------------
      LE_VIEW_SHOW_GAMESAVES,
      LE_VIEW_SHOW_SETTINGS,
      LE_VIEW_SHOW_OPTIONS,
      LE_VIEW_SHOW_FEATS,
      LE_VIEW_SHOW_FEATS_ADD,
      LE_VIEW_SHOW_STATS,
      LE_VIEW_SHOW_STATS_ADD,
      LE_VIEW_SHOW_STATS_MIN,
      //-------------
      LE_VIEW_UPDATE_ACTION_PANEL_CLEAR,
      LE_VIEW_UPDATE_ACTION_PANEL,
      LE_VIEW_UPDATE_MENU,
      LE_VIEW_UPDATE_STATUS_BAR,
      LE_VIEW_UPDATE_EVENTVIEWER,
      LE_VIEW_IMAGE_SELECT,
      LE_VIEW_APPEND_EVENT,
      LE_VIEW_CONTROL_NAME,
      //-------------
      LE_SHOW_CONVERSATIONS,
      LE_SHOW_INFLUENCES,
      LE_SHOW_COMBATS,
      LE_SHOW_ITEROGATIONS,
      LE_SHOW_REMOVALS,
      LE_SHOW_TAKEOVERS,
      LE_SHOW_OBSERVATIONS,
      //-------------
      LE_SHOW_METRIC_ALIEN_MOVE,
      LE_SHOW_METRIC_ALIEN_MOVE_DETAIL,
      LE_SHOW_METRIC_ALIEN_MOVE_STD_DEV,
      LE_SHOW_METRIC_ALIEN_MOVE_CHOOSE,
      LE_SHOW_METRIC_ALIEN_MOVE_COMBO,
      //-------------
      LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS,
      LE_SHOW_ALIEN_METRIC_COMBAT_ADD,
      //-------------
      LE_TIMER_ELAPED,
      SHOW_SHUFFLE_STACK,
      LE_INFLUENCE_CHANGE,
      LE_GAMESTATE_TIED_UP,
      LE_END_ENUM
   }
   //----------------------------------------------------------------------------
   public class Logger
   {
      const int NUM_LOG_LEVELS = (int)LogEnum.LE_END_ENUM;
      public static bool[] theLogLevel = new bool[NUM_LOG_LEVELS];
      public static string theLogDirectory = "";
      private static string theFileName = "";
      private static bool theIsLogFileCreated = false;
      private static Mutex theMutex = new Mutex();
      //--------------------------------------------------
      static public bool SetInitial()
      {
         try // create the file
         {
            if (false == Directory.Exists(theLogDirectory))
               Directory.CreateDirectory(theLogDirectory);
            theFileName = theLogDirectory + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt";
            FileInfo f = new FileInfo(theFileName);
            f.Create();
            theIsLogFileCreated = true;
         }
         catch (DirectoryNotFoundException dirException)
         {
            System.Diagnostics.Debug.WriteLine("SetInitial(): create file\n" + dirException.ToString());
         }
         catch (FileNotFoundException fileException)
         {
            System.Diagnostics.Debug.WriteLine("SetInitial(): create file\n" + fileException.ToString());
         }
         catch (IOException ioException)
         {
            System.Diagnostics.Debug.WriteLine("SetInitial(): create file\n" + ioException.ToString());
         }
         catch (Exception ex)
         {
            System.Diagnostics.Debug.WriteLine("SetInitial(): create file\n" + ex.ToString());
         }
         SetOn(LogEnum.LE_ERROR);
         //SetOn(LogEnum.LE_SHOW_UNIT_TEST);
         //SetOn(LogEnum.LE_GAME_INIT);
         //SetOn(LogEnum.LE_GAME_INIT_VERSION);
         SetOn(LogEnum.LE_GAME_INIT_LOAD);
         //SetOn(LogEnum.LE_SHOW_SCREEN_SIZE);
         SetOn(LogEnum.LE_GAME_END);
         SetOn(LogEnum.LE_GAME_END_CHECK);
         SetOn(LogEnum.LE_NEXT_ACTION);
         //SetOn(LogEnum.LE_VIEW_UPDATE_WINDOW);
         SetOn(LogEnum.LE_SHOW_RESET_PHASE);
         //-------------
         SetOn(LogEnum.LE_SHOW_ALIEN_ADD);
         SetOn(LogEnum.LE_SHOW_TOWNS_ADD);
         SetOn(LogEnum.LE_SHOW_WARY_ADD);
         SetOn(LogEnum.LE_SHOW_SKEPTICAL_ADD);
         //-------------
         SetOn(LogEnum.LE_SHOW_RANDOM_MOVE);
         SetOn(LogEnum.LE_SHOW_TOWN_MOVE);
         SetOn(LogEnum.LE_SHOW_ALIEN_MOVE);
         //-------------
         //SetOn(LogEnum.LE_UNDO_COMMAND);
         //SetOn(LogEnum.LE_MOVE_STACKING);
         //SetOn(LogEnum.LE_MOVE_COUNT);
         //SetOn(LogEnum.LE_MOVE_KIA_RESULTS);
         //SetOn(LogEnum.LE_SHOW_STACK_ADD);
         //SetOn(LogEnum.LE_SHOW_STACK_DEL);
         //SetOn(LogEnum.LE_SHOW_STACK_VIEW);
         //SetOn(LogEnum.LE_SHOW_MAIN_CLEAR);
         //SetOn(LogEnum.LE_SHOW_ENTERED_HEX);
         //SetOn(LogEnum.LE_SHOW_BUTTON_MOVE);
         //SetOn(LogEnum.LE_SHOW_ROLL_STATE);
         //SetOn(LogEnum.LE_SHOW_ROLL_RESET);
         //SetOn(LogEnum.LE_SHOW_DICE_MOVING);
         //SetOn(LogEnum.LE_SHOW_UPLOAD_GAME);
         //SetOn(LogEnum.LE_SHOW_VP_TOTAL);
         //SetOn(LogEnum.LE_SHOW_TERRITORIES);
         //SetOn(LogEnum.LE_SHOW_TERRITORY_ITERATION);
         //-------------
         //SetOn(LogEnum.LE_SHOW_MIM);
         //SetOn(LogEnum.LE_SHOW_MIM_ADD);
         //SetOn(LogEnum.LE_SHOW_MIM_CLEAR);
         //SetOn(LogEnum.LE_SHOW_MIM_BEST_PATH);
         //SetOn(LogEnum.LE_SHOW_MIM_PATH_REDUCE);
         //-------------
         SetOn(LogEnum.LE_SHOW_UNCONTROLLED);
         SetOn(LogEnum.LE_SHOW_CONTROLLED);
         SetOn(LogEnum.LE_SHOW_UNKNOWN_ALIEN);
         SetOn(LogEnum.LE_SHOW_KNOWN_ALIEN);
         //-------------
         //SetOn(LogEnum.LE_VIEW_SHOW_GAMESAVES);
         //SetOn(LogEnum.LE_VIEW_SHOW_SETTINGS);
         //SetOn(LogEnum.LE_VIEW_SHOW_OPTIONS);
         //SetOn(LogEnum.LE_VIEW_SHOW_FEATS);
         //SetOn(LogEnum.LE_VIEW_SHOW_FEATS_ADD);
         //SetOn(LogEnum.LE_VIEW_SHOW_STATS);
         //SetOn(LogEnum.LE_VIEW_SHOW_STATS_ADD);
         //SetOn(LogEnum.LE_VIEW_SHOW_STATS_MIN);
         //-------------
         //SetOn(LogEnum.LE_VIEW_UPDATE_ACTION_PANEL_CLEAR);
         //SetOn(LogEnum.LE_VIEW_UPDATE_ACTION_PANEL);
         SetOn(LogEnum.LE_VIEW_UPDATE_EVENTVIEWER);
         //SetOn(LogEnum.LE_VIEW_UPDATE_MENU);
         //SetOn(LogEnum.LE_VIEW_UPDATE_STATUS_BAR);
         //SetOn(LogEnum.LE_VIEW_IMAGE_SELECT);
         //SetOn(LogEnum.LE_VIEW_APPEND_EVENT);
         //SetOn(LogEnum.LE_VIEW_CONTROL_NAME);
         //-------------
         SetOn(LogEnum.LE_SHOW_CONVERSATIONS);
         SetOn(LogEnum.LE_SHOW_INFLUENCES);
         SetOn(LogEnum.LE_SHOW_COMBATS);
         SetOn(LogEnum.LE_SHOW_ITEROGATIONS);
         SetOn(LogEnum.LE_SHOW_REMOVALS);
         SetOn(LogEnum.LE_SHOW_TAKEOVERS);
         //SetOn(LogEnum.LE_SHOW_OBSERVATIONS);
         //-------------
         SetOn(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE);
         //SetOn(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_DETAIL);
         SetOn(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_STD_DEV);
         SetOn(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_CHOOSE);
         SetOn(LogEnum.LE_SHOW_METRIC_ALIEN_MOVE_COMBO);
         //-------------
         SetOn(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_DETAILS);
         SetOn(LogEnum.LE_SHOW_ALIEN_METRIC_COMBAT_ADD);
         //-------------
         //SetOn(LogEnum.LE_TIMER_ELAPED);
         //SetOn(LogEnum.SHOW_SHUFFLE_STACK);
         //SetOn(LogEnum.LE_INFLUENCE_CHANGE);
         //SetOn(LogEnum.LE_GAMESTATE_TIED_UP);
         return true;
      }
      static public void SetOn(LogEnum logLevel)
      {
         if ((int)logLevel < NUM_LOG_LEVELS)
            theLogLevel[(int)logLevel] = true;
      }
      static public void SetOff(LogEnum logLevel)
      {
         if ((int)logLevel < NUM_LOG_LEVELS)
            theLogLevel[(int)logLevel] = false;
      }
      static public void Log(LogEnum logLevel, string description)
      {
         if (true == theLogLevel[(int)logLevel])
         {
            theMutex.WaitOne();
            System.Diagnostics.Debug.WriteLine("{0} {1}", logLevel.ToString(), description);
            if (false == theIsLogFileCreated)
            {
               theMutex.ReleaseMutex();
               return;
            }
            try
            {
               FileInfo file = new FileInfo(theFileName);
               if (true == File.Exists(theFileName))
               {
                  StreamWriter swriter = File.AppendText(theFileName);
                  swriter.Write(logLevel.ToString());
                  swriter.Write(" ");
                  swriter.Write(description);
                  swriter.Write("\n");
                  swriter.Close();
               }
            }
            catch (FileNotFoundException fileex)
            {
               System.Diagnostics.Debug.WriteLine("Log(): ll=" + logLevel.ToString() + " desc=" + description + "\n" + fileex.ToString());
            }
            catch (IOException)
            {
               //System.Diagnostics.Debug.WriteLine("Log(): ll=" + logLevel.ToString() + " desc=" + description + "\n" + ioex.ToString());
            }
            catch (Exception ex)
            {
               System.Diagnostics.Debug.WriteLine("Log(): ll=" + logLevel.ToString() + " desc=" + description + "\n" + ex.ToString());
            }
            finally
            {
               theMutex.ReleaseMutex();
            }
         }
      }
   }
}
