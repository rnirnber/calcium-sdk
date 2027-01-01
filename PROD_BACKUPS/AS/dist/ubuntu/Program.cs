using System.Runtime.CompilerServices;
using Cairo;
using Gio; 
using Gtk;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata; 

namespace AS;

[JsonSerializable(typeof(List<int>))]
internal partial  class JSON_CTX : JsonSerializerContext
{
        
}

class Program
{
    private static Gtk.Application _App;
    private static Gtk.ApplicationWindow _Window;
    private static int _WinWidth = 318;
    private static int _WinHeight = 212;
    private static int _XScaleFactor = 1;
    private static int _YScaleFactor = 1;
    public static DrawingArea AppCanvas;
    
    /*
     * App Modes
     * 1) Main Menu
     * 2) Create initial Initial Dialog
     * 3) Showing Initial Dialog
     * 4) Render Main Scene
     */
     
    private static int _AppMode = 4;
    
    private static TextDialog _CurrentDialog;
    private static int _CurrentScene = 1;
    
    private static int _LastAppMode = -1;
    private static Dictionary<int, List<int>> _AssetsCache = new Dictionary<int, List<int>>();
    private static int _LetterSpaceSize = 4;
    private static int _WordSpaceSize = 6;

    private static List<int> CurrentForbiddenAllowed = new List<int>();
    private static List<int> CurrentSceneTiles = new List<int>();
        private static int CurrentPlayerX = -1;
        private static int CurrentPlayerY = -1;
        private static int CurrentScreenX = 0;
        private static int CurrentScreenY = 0;
        // up = 1, down = 2, left = 3, right = 4
        private static int CurrentPlayerDir = 1;
    
        private static int GetMapX()
        {
            return CurrentPlayerX - CurrentScreenX;
        }
    
        private static int GetMapY()
        {
            return CurrentPlayerY - CurrentScreenY;
        }
    
    [STAThread]
    static void Main(string[] args)
    {
        var app = Gtk.Application.New("org.gir.core.AS", ApplicationFlags.FlagsNone);
        _App = app;
        
        app.OnActivate += (sender, e) =>
        {
            _WinWidth = GetWinWidth();
            _WinHeight = GetWinHeight();
            _XScaleFactor =  GetXScaleFactor(_WinWidth);
            _YScaleFactor = GetYScaleFactor(_WinHeight);
            
            var win = Gtk.ApplicationWindow.New((Gtk.Application)sender!);
            _Window = win;
            _Window.Fullscreen();
            win.Title = "AS";
            
            AppCanvas = Gtk.DrawingArea.New();
            AppCanvas.SetSizeRequest(_WinWidth, _WinHeight);
            
            win.SetDefaultSize(_WinWidth, _WinHeight);
            win.Resizable = false;

            var fixed_area = new Fixed();
            fixed_area.Put(AppCanvas, 0, 0);
            win.Child = fixed_area;
            
            var keyController = EventControllerKey.New();

            keyController.OnKeyReleased += ((s, e) =>
            {
                var key = e.Keyval;
                if (_AppMode == 3)
                {
                    if (key == 65363 && _AppMode == 3)
                    {
                        _CurrentDialog.Next();
                    }

                    if (key == 65361 && _AppMode == 3)
                    {
                        _CurrentDialog.Prev();
                    }
                    AppCanvas.QueueDraw();
                }
                if (_AppMode == 4 && key == 65362)
                {
                    var orig_player_dir = CurrentPlayerDir;
                    CurrentPlayerDir = 1;
                    if (orig_player_dir != CurrentPlayerDir)
                    {
                        AppCanvas.QueueDraw();
                        return;
                    }
                    if (MovementAllowed(_CurrentScene))
                    {
                        CurrentPlayerY--;
                        if (CurrentScreenY > 0)
                        {
                            CurrentScreenY--;
                        }
                    }
                    else
                    {
                        if (CurrentScreenY < 3)
                        {
                            CurrentScreenY++;   
                        }
                    }
                }
                if (_AppMode == 4 && key == 65364)
                {
                    var orig_player_dir = CurrentPlayerDir;
                    CurrentPlayerDir = 2;
                    if (orig_player_dir != CurrentPlayerDir)
                    {
                        AppCanvas.QueueDraw();
                        return;
                    }
                    
                    if (MovementAllowed(_CurrentScene))
                    {
                        CurrentPlayerY++;
                        if (CurrentScreenY < 3)
                        {
                            CurrentScreenY++;
                        }
                    }
                    else
                    {
                        if (CurrentScreenY > 0)
                        {
                            CurrentScreenY--;   
                        }
                    }
                }
                if (_AppMode == 4 && key == 65361)
                {
                    var orig_player_dir = CurrentPlayerDir;
                    CurrentPlayerDir = 3;
                    if (orig_player_dir != CurrentPlayerDir)
                    {
                        AppCanvas.QueueDraw();
                        return;
                    }
                    if (MovementAllowed(_CurrentScene))
                    {
                        CurrentPlayerX--;
                        if (CurrentScreenX > 0)
                        {
                            CurrentScreenX--;
                        }
                    }
                    else
                    {
                        if (CurrentScreenX < 5)
                        {
                            CurrentScreenX++;   
                        }
                    }
                }

                if (_AppMode == 4 && key == 65363)
                {
                    var orig_player_dir = CurrentPlayerDir;
                    CurrentPlayerDir = 4;
                    if (orig_player_dir != CurrentPlayerDir)
                    {
                        AppCanvas.QueueDraw();
                        return;
                    }

                    
                    if (MovementAllowed((_CurrentScene)))
                    {
                        CurrentPlayerX++;         
                        if (CurrentScreenX < 5)
                        {
                            CurrentScreenX++;
                        }
                    }
                    else
                    {
                        if (CurrentScreenX > 0)
                        {
                            CurrentScreenX--;   
                        }
                    }
                }
                AppCanvas.QueueDraw();
             });
        
            _Window.AddController(keyController);
            
            win.Present();
            
            AppCanvas.SetDrawFunc((area, ctx, width, height) =>
            {
                ctx.Antialias = Antialias.Best;
                switch (_AppMode)
                {
                    case 1:
                        if (_LastAppMode != _AppMode)
                        {
                            _AppMode = 1;
                            _LastAppMode = 1;
                            RenderMainMenu(ctx);
                        }
                        break;

                    case 2:
                        if (_CurrentDialog == null)
                        {
                            _CurrentDialog = MakeDialog(GetInitialDialog(_CurrentScene), (() =>
                            {
                                _AppMode = 1;
                                AppCanvas.QueueDraw();
                            }));
                            _CurrentDialog.Render(ctx);                            
                            _AppMode = 3;
                        }
                        break;
                    case 3:
                        _CurrentDialog.Render(ctx);
                        break;
                    case 4:
                        if (CurrentPlayerX == -1)
                        {
                            EnterScene1();
                        }
                        RenderMap(ctx);
                        RenderPlayer(ctx);
                        break;
                    default:
                        break;
                }
            });
        };
        app.RunWithSynchronizationContext(args);

    }

    private static void EnterScene1()
    {
        CurrentPlayerX = 17;
        CurrentPlayerY = 6;
        CurrentScreenX = 1;
        CurrentScreenY = 2;

        CurrentSceneTiles = GetSceneDataForTile_1();
        CurrentForbiddenAllowed = GetForbiddenAllowedTilesForScene(_CurrentScene);
    }

    private static double _GetRedAsDecimal(int red)
    {
        return ((double) red / (double) 255);
    }
    private static double _GetGreenAsDecimal(int green)
    {
        return ((double) green / (double) 255);
    }
    private static double _GetBlueAsDecimal(int blue)
    {
        return ((double) blue / (double) 255);
    }

    private static void RenderPlayer(Context ctx)
    {
        var movement_allowed = MovementAllowed(_CurrentScene);
        if (CurrentPlayerDir == 1)
        {
            Renderplayerup(ctx, CurrentScreenX, CurrentScreenY);
        }

        if (CurrentPlayerDir == 2)
        {
            Renderplayerdown(ctx, CurrentScreenX, CurrentScreenY);
        }
        if (CurrentPlayerDir == 3)
        {
            Renderplayerleft(ctx, CurrentScreenX, CurrentScreenY);
        }
        if (CurrentPlayerDir == 4)
        {
            Renderplayerright(ctx, CurrentScreenX, CurrentScreenY);
        }

    }
    private static void RenderMap(Context ctx)
    {
        var x_off = 0;
        var y_off = 0;
        var map_x = CurrentPlayerX - CurrentScreenX;
        var map_y = CurrentPlayerY - CurrentScreenY;
        
        // ISSUE IS THAT MAP_X needs to change from 16 + 17 + 18
        for (int i = 0; i < 6; i++)
        {
            for (int k = 0; k < 4; k++)
            {
                var tile_idx = CurrentSceneTiles.FindIndex((t) => t == ((map_x + i) * 1000 * 10) + map_y + k);
                var tile_num = -1;
                if (tile_idx == -1)
                {
                    tile_num = GetDefaultTileForScene(_CurrentScene);
                }
                else
                {
                    tile_num = CurrentSceneTiles[tile_idx + 1];
                }
                RenderAsset(tile_num, i, k, ctx, 255, 255, 255);
                y_off++;
            }
            x_off++;
        }
    }

    static void RenderMainMenu(Context ctx)
    {
        int[] rects = [6,12,308,7,12,308,8,12,308,9,12,308,10,12,308,11,12,39,11,49,267,11,280,280,11,283,308,12,12,36,12,52,265,12,285,308,13,12,34,13,54,262,13,287,287,13,289,308,14,12,32,14,56,261,14,289,308,15,12,31,15,57,258,15,291,308,16,12,30,16,58,257,16,292,308,17,12,29,17,59,255,17,294,308,18,12,28,18,60,69,18,74,77,18,85,87,18,92,96,18,100,100,18,109,112,18,117,123,18,127,127,18,140,143,18,147,150,18,159,165,18,169,177,18,185,187,18,199,202,18,211,212,18,219,220,18,227,227,18,232,237,18,239,254,18,268,268,18,271,271,18,295,308,19,12,28,19,60,70,19,73,76,19,79,81,19,86,88,19,91,96,19,100,101,19,104,105,19,109,114,19,118,124,19,126,127,19,131,134,19,136,137,19,140,143,19,145,151,19,154,156,19,160,166,19,168,176,19,179,181,19,186,188,19,191,194,19,200,202,19,206,209,19,211,212,19,214,216,19,219,220,19,222,224,19,227,228,19,231,236,19,239,253,19,278,278,19,297,308,20,12,27,20,61,70,20,73,75,20,77,83,20,87,88,20,91,96,20,100,101,20,104,106,20,109,114,20,119,124,20,126,127,20,131,137,20,141,142,20,144,151,20,154,156,20,161,166,20,168,175,20,177,183,20,187,188,20,191,197,20,201,202,20,206,211,20,213,219,20,221,228,20,231,236,20,240,253,20,298,308,21,12,27,21,61,70,21,73,74,21,76,84,21,88,88,21,91,96,21,100,101,21,104,106,21,109,114,21,116,116,21,120,124,21,126,127,21,131,138,21,141,141,21,144,151,21,154,156,21,158,158,21,162,166,21,168,174,21,176,184,21,187,188,21,191,198,21,202,202,21,206,211,21,213,219,21,221,228,21,231,235,21,237,237,21,240,252,21,299,308,22,12,26,22,42,42,22,62,70,22,73,74,22,76,85,22,88,88,22,91,96,22,100,101,22,104,106,22,109,114,22,116,117,22,121,124,22,126,127,22,131,139,22,143,151,22,154,156,22,158,159,22,163,166,22,168,174,22,176,185,22,187,188,22,191,199,22,202,202,22,206,211,22,215,219,22,223,228,22,231,235,22,237,237,22,240,251,22,300,308,23,12,26,23,47,47,23,62,70,23,73,74,23,76,85,23,88,88,23,91,96,23,100,101,23,108,114,23,116,118,23,122,124,23,126,127,23,135,139,23,142,151,23,154,156,23,158,160,23,164,166,23,168,173,23,176,185,23,188,188,23,191,199,23,202,202,23,210,212,23,218,220,23,226,228,23,231,234,23,236,238,23,241,250,23,301,308,24,12,25,24,48,48,24,63,70,24,73,74,24,76,85,24,88,88,24,91,96,24,100,101,24,104,105,24,108,114,24,116,119,24,122,124,24,126,127,24,131,139,24,142,151,24,154,156,24,158,161,24,164,166,24,168,173,24,176,185,24,187,188,24,191,199,24,202,202,24,206,214,24,219,222,24,227,228,24,231,234,24,241,250,24,302,308,25,12,25,25,63,70,25,73,74,25,77,85,25,87,88,25,91,96,25,100,101,25,104,105,25,109,114,25,116,120,25,123,124,25,126,127,25,131,139,25,142,151,25,154,156,25,158,162,25,165,166,25,168,173,25,176,185,25,187,188,25,191,199,25,202,202,25,206,216,25,219,224,25,227,228,25,231,233,25,235,239,25,242,249,25,261,261,25,302,308,26,12,25,26,63,70,26,73,74,26,77,85,26,87,88,26,91,96,26,100,101,26,104,106,26,109,114,26,116,121,26,124,124,26,126,127,26,131,139,26,142,151,26,154,156,26,158,163,26,166,166,26,168,174,26,177,185,26,187,188,26,191,198,26,201,202,26,206,217,26,220,225,26,228,228,26,231,233,26,235,239,26,242,249,26,258,269,26,271,271,26,302,308,27,12,25,27,36,36,27,63,70,27,73,74,27,78,84,27,86,88,27,92,96,27,100,101,27,104,107,27,110,114,27,116,122,27,126,127,27,131,139,27,142,151,27,154,156,27,158,164,27,168,174,27,178,184,27,186,188,27,191,198,27,201,202,27,206,217,27,220,225,27,227,228,27,231,232,27,234,240,27,243,248,27,256,273,27,303,308,28,12,25,28,39,39,28,51,51,28,63,70,28,73,75,28,80,82,28,86,89,28,93,95,28,100,101,28,104,108,28,111,114,28,116,123,28,126,127,28,131,135,28,137,139,28,142,151,28,154,156,28,158,165,28,168,175,28,180,182,28,185,188,28,192,196,28,200,202,28,206,210,28,213,217,28,219,219,28,221,225,28,227,228,28,231,232,28,234,240,28,243,248,28,254,273,28,275,275,28,304,308,29,12,25,29,46,46,29,63,70,29,73,76,29,84,90,29,96,96,29,100,100,29,105,108,29,117,124,29,126,127,29,137,138,29,143,150,29,155,155,29,159,166,29,168,176,29,184,187,29,199,202,29,218,219,29,226,227,29,234,240,29,244,248,29,253,275,29,303,308,30,12,25,30,63,70,30,73,248,30,252,276,30,284,284,30,304,308,31,12,25,31,63,70,31,73,248,31,251,277,31,304,308,32,12,25,32,63,69,32,73,105,32,113,124,32,133,173,32,178,181,32,186,187,32,191,206,32,210,248,32,250,278,32,304,308,33,12,25,33,63,67,33,72,106,33,109,110,33,114,126,33,129,130,33,133,175,33,178,182,33,186,188,33,190,191,33,194,207,33,210,279,33,305,308,34,12,26,34,62,106,34,109,111,34,114,126,34,129,130,34,134,175,34,178,182,34,187,188,34,190,207,34,210,280,34,305,308,35,12,26,35,62,106,35,109,110,35,113,126,35,129,130,35,133,175,35,178,182,35,184,184,35,188,188,35,190,207,35,210,280,35,305,308,36,12,27,36,61,106,36,113,113,36,118,118,36,122,126,36,132,135,36,144,144,36,153,153,36,157,158,36,163,164,36,170,172,36,178,182,36,184,185,36,188,188,36,190,191,36,194,194,36,206,207,36,213,214,36,219,219,36,225,225,36,231,231,36,235,235,36,241,281,36,306,308,37,12,27,37,61,106,37,109,110,37,114,114,37,117,119,37,121,126,37,129,130,37,132,134,37,137,137,37,140,140,37,143,145,37,147,148,37,151,151,37,154,154,37,157,157,37,160,161,37,164,164,37,168,168,37,171,171,37,174,174,37,178,182,37,184,186,37,190,191,37,194,195,37,200,200,37,204,204,37,207,207,37,211,211,37,214,214,37,217,217,37,219,220,37,227,227,37,230,230,37,233,233,37,236,236,37,241,281,37,289,289,37,306,308,38,12,28,38,60,106,38,109,111,38,114,115,38,118,118,38,120,126,38,129,130,38,133,135,38,140,141,38,144,144,38,146,148,38,150,151,38,154,154,38,157,157,38,160,161,38,164,164,38,167,168,38,171,171,38,174,175,38,178,182,38,184,186,38,190,191,38,194,195,38,198,200,38,203,204,38,207,207,38,210,211,38,220,220,38,223,225,38,227,227,38,230,230,38,236,236,38,239,282,38,305,308,39,12,28,39,60,106,39,109,110,39,114,115,39,118,118,39,120,126,39,129,130,39,133,134,39,137,137,39,140,141,39,144,144,39,146,148,39,150,151,39,154,154,39,157,157,39,160,161,39,164,164,39,167,168,39,171,171,39,174,174,39,178,182,39,184,187,39,190,191,39,194,195,39,198,200,39,203,204,39,207,207,39,211,211,39,214,214,39,217,220,39,223,224,39,230,230,39,233,236,39,239,283,39,306,308,40,12,29,40,59,105,40,113,116,40,119,124,40,130,130,40,134,134,40,141,142,40,145,147,40,158,158,40,163,164,40,172,172,40,178,181,40,185,188,40,190,191,40,199,199,40,213,214,40,219,219,40,224,224,40,226,231,40,240,283,40,306,308,41,12,30,41,58,116,41,119,142,41,145,224,41,231,283,41,292,292,41,306,308,42,12,16,42,19,31,42,57,116,42,118,142,42,144,224,42,227,229,42,231,283,42,307,308,43,12,15,43,19,32,43,56,114,43,118,140,43,144,224,43,230,283,43,306,308,44,12,15,44,19,34,44,54,283,44,306,308,45,12,14,45,19,24,45,26,36,45,52,119,45,121,284,45,306,308,46,12,14,46,19,23,46,26,38,46,50,79,46,86,119,46,122,284,46,306,308,47,12,14,47,19,22,47,26,77,47,88,120,47,122,283,47,306,308,48,12,13,48,18,22,48,26,76,48,89,120,48,123,239,48,246,283,48,306,308,49,12,13,49,19,21,49,26,31,49,33,76,49,89,120,49,123,170,49,172,238,49,247,283,49,306,308,50,19,21,50,26,30,50,33,75,50,84,85,50,90,120,50,124,171,50,173,237,50,243,243,50,248,283,50,305,308,51,19,20,51,26,29,51,33,75,51,84,85,51,90,121,51,124,171,51,173,236,51,249,283,51,305,308,52,20,20,52,26,29,52,33,75,52,82,82,52,90,121,52,125,157,52,160,171,52,174,236,52,249,282,52,304,308,53,27,28,53,33,75,53,79,79,53,83,83,53,90,121,53,125,155,53,159,171,53,174,236,53,240,240,53,249,282,53,304,308,54,27,27,54,33,75,54,90,121,54,126,154,54,159,172,54,175,236,54,243,243,54,249,282,54,290,290,54,303,308,55,34,36,55,39,75,55,90,122,55,126,153,55,158,172,55,175,236,55,249,282,55,290,290,55,303,308,56,35,35,56,39,50,56,52,76,56,89,122,56,126,152,56,157,172,56,176,236,56,249,281,56,302,308,57,38,50,57,52,76,57,89,122,57,127,151,57,157,172,57,176,237,57,248,281,57,302,308,58,38,50,58,53,77,58,88,122,58,127,150,58,156,173,58,177,238,58,247,279,58,302,308,59,25,25,59,32,32,59,38,39,59,42,51,59,53,79,59,86,123,59,128,149,59,156,173,59,177,222,59,225,239,59,246,278,59,301,308,60,25,25,60,32,32,60,38,39,60,44,51,60,54,123,60,128,148,60,155,173,60,178,220,60,224,277,60,301,308,61,25,25,61,32,32,61,38,39,61,44,51,61,54,123,61,128,148,61,155,173,61,178,218,61,224,277,61,300,308,62,32,32,62,38,39,62,44,51,62,55,84,62,88,102,62,104,123,62,129,147,62,154,173,62,179,217,62,223,275,62,300,308,63,32,32,63,38,39,63,44,46,63,49,49,63,51,52,63,55,83,63,87,102,63,105,123,63,129,147,63,154,174,63,179,216,63,222,272,63,283,283,63,298,308,64,39,39,64,44,46,64,51,52,64,56,82,64,86,103,64,105,124,64,130,146,64,153,174,64,179,215,64,222,269,64,297,308,65,44,46,65,51,52,65,56,80,65,86,103,65,106,124,65,130,146,65,153,163,65,165,170,65,173,174,65,181,187,65,189,214,65,221,268,65,296,308,66,44,46,66,51,52,66,57,79,66,85,104,66,107,124,66,130,145,66,152,162,66,165,169,66,173,174,66,181,186,66,189,194,66,197,213,66,221,267,66,295,308,67,45,46,67,51,52,67,58,79,67,85,104,67,108,124,67,131,145,67,152,161,67,165,169,67,173,175,67,181,185,67,189,193,67,197,202,67,205,212,67,220,265,67,279,279,67,294,308,68,45,46,68,51,52,68,58,78,68,84,105,68,108,124,68,131,144,68,151,155,68,157,160,68,165,168,68,173,175,68,181,184,68,189,193,68,197,201,68,205,211,68,220,264,68,291,308,69,45,45,69,51,52,69,58,77,69,84,105,69,109,124,69,131,144,69,151,154,69,158,160,69,166,168,69,173,175,69,182,184,69,189,192,69,197,201,69,205,210,69,219,264,69,288,288,69,290,308,70,45,45,70,51,51,70,58,77,70,83,105,70,110,125,70,132,143,70,150,153,70,158,160,70,166,167,70,174,175,70,182,184,70,189,192,70,197,200,70,205,209,70,218,264,70,285,285,70,287,308,71,51,51,71,59,76,71,83,106,71,110,125,71,132,143,71,150,153,71,159,159,71,166,167,71,174,175,71,182,183,71,188,191,71,196,200,71,205,209,71,218,264,71,282,282,71,284,308,72,51,51,72,59,62,72,65,75,72,82,106,72,111,125,72,132,143,72,150,152,72,166,167,72,174,175,72,183,183,72,188,191,72,196,199,72,204,208,72,217,264,72,266,266,72,280,308,73,51,51,73,60,61,73,65,75,73,81,107,73,111,125,73,132,140,73,142,142,73,150,152,73,166,167,73,174,175,73,183,183,73,188,191,73,196,199,73,204,207,73,217,269,73,272,272,73,274,275,73,277,308,74,51,51,74,60,60,74,65,74,74,81,107,74,112,125,74,133,139,74,150,152,74,166,166,74,174,174,74,189,191,74,196,199,74,204,207,74,216,217,74,219,308,75,60,60,75,65,69,75,72,74,75,81,107,75,113,125,75,133,139,75,151,151,75,166,166,75,174,174,75,189,190,75,196,198,75,204,206,75,219,308,76,65,69,76,72,73,76,80,108,76,113,125,76,133,138,76,166,166,76,174,174,76,190,190,76,196,198,76,204,206,76,215,215,76,219,308,77,67,68,77,72,73,77,80,108,77,114,125,77,133,134,77,136,137,77,149,149,77,196,197,77,204,206,77,219,308,78,64,64,78,67,67,78,72,73,78,80,85,78,88,93,78,96,102,78,104,109,78,114,117,78,120,125,78,136,137,78,149,150,78,204,204,78,214,214,78,219,308,79,64,64,79,72,72,79,80,84,79,88,92,79,96,101,79,104,109,79,115,116,79,120,124,79,136,137,79,149,150,79,219,223,79,226,308,80,64,64,80,72,72,80,80,84,80,88,92,80,96,100,80,104,108,80,115,116,80,120,124,80,136,136,80,149,150,80,220,222,80,226,308,81,64,64,81,80,83,81,88,91,81,96,99,81,104,107,81,121,123,81,136,136,81,149,150,81,218,218,81,220,221,81,225,308,82,64,64,82,80,83,82,88,91,82,96,99,82,104,107,82,121,123,82,136,136,82,149,150,82,218,218,82,225,308,83,64,64,83,80,82,83,87,90,83,96,99,83,104,107,83,121,122,83,149,150,83,218,218,83,225,225,83,227,230,83,232,308,84,64,64,84,80,82,84,87,90,84,96,98,84,103,106,84,121,122,84,148,149,84,218,218,84,225,225,84,228,229,84,232,308,85,80,82,85,87,90,85,95,95,85,98,98,85,103,106,85,121,122,85,148,149,85,218,218,85,225,225,85,228,228,85,232,308,86,81,82,86,87,90,86,95,96,86,103,103,86,105,106,86,120,122,86,148,149,86,218,218,86,225,225,86,232,308,87,87,89,87,95,97,87,120,121,87,148,149,87,218,218,87,225,225,87,232,232,87,234,237,87,239,308,88,88,89,88,95,97,88,120,121,88,218,218,88,225,225,88,232,232,88,234,236,88,239,308,89,95,97,89,218,218,89,225,225,89,232,232,89,235,235,89,239,281,89,283,308,90,225,225,90,232,232,90,239,240,90,243,281,90,283,308,91,225,225,91,232,232,91,239,239,91,243,281,91,284,308,92,232,232,92,243,282,92,284,308,93,232,232,93,243,282,93,285,308,94,232,232,94,242,282,94,285,308,95,232,232,95,242,246,95,248,282,95,286,308,96,242,245,96,248,283,96,286,308,97,243,244,97,248,283,97,287,308,98,243,244,98,248,283,98,287,308,99,249,283,99,288,308,100,249,252,100,255,283,100,288,308,101,249,251,101,255,284,101,289,308,102,249,250,102,255,284,102,289,308,103,250,250,103,255,256,103,258,284,103,290,308,104,255,256,104,258,284,104,290,308,105,255,256,105,258,285,105,291,308,106,256,256,106,260,285,106,291,308,107,256,256,107,260,285,107,291,308,108,260,285,108,292,308,109,260,261,109,264,285,109,292,308,110,260,261,110,264,286,110,293,308,111,260,261,111,264,286,111,293,308,112,260,261,112,265,286,112,293,308,113,260,261,113,265,286,113,294,308,114,261,261,114,265,268,114,270,286,114,294,308,115,265,267,115,270,287,115,294,308,116,265,267,116,270,287,116,295,308,117,266,267,117,270,287,117,295,308,118,266,267,118,271,287,118,296,308,119,266,267,119,271,287,119,296,308,120,271,273,120,275,287,120,296,308,121,271,273,121,276,288,121,297,308,122,271,273,122,277,288,122,297,308,123,272,273,123,277,288,123,297,308,124,272,273,124,277,288,124,297,308,125,272,272,125,277,288,125,298,308,126,277,278,126,280,281,126,284,288,126,298,308,127,277,278,127,284,289,127,298,308,128,277,278,128,284,289,128,299,308,129,277,278,129,284,289,129,299,308,130,278,278,130,284,288,130,299,308,131,284,287,131,299,308,132,285,287,132,300,308,133,285,286,133,300,308,134,286,286,134,300,308,135,300,308,136,300,308,137,301,308,138,301,308,139,290,290,139,301,308,140,290,290,140,301,301,140,303,308,141,290,290,141,303,308,142,290,290,142,303,308,143,290,290,143,303,304,143,306,308,144,290,290,144,303,304,144,306,308,145,303,304,145,307,308,146,303,304,147,303,304,148,303,304,149,303,304,150,303,304,179,13,16,179,18,21,179,39,42,179,77,77,179,81,83,179,86,88,179,92,92,180,14,16,180,19,20,180,37,42,180,76,76,180,82,84,180,87,87,180,92,93,181,14,17,181,19,20,181,37,38,181,75,76,181,82,85,181,87,87,181,93,93,182,14,20,182,23,24,182,27,28,182,30,30,182,32,33,182,37,38,182,46,48,182,50,51,182,53,54,182,56,57,182,60,61,182,75,76,182,82,82,182,84,85,182,87,87,182,93,94,183,14,15,183,17,20,183,22,22,183,25,25,183,28,30,183,32,32,183,37,38,183,40,43,183,45,45,183,48,48,183,51,52,183,54,54,183,57,57,183,62,62,183,75,76,183,82,82,183,85,87,183,93,94,184,14,15,184,18,20,184,22,25,184,28,28,184,30,30,184,32,32,184,38,38,184,42,42,184,46,48,184,51,51,184,54,54,184,57,57,184,60,62,184,75,76,184,82,82,184,85,87,184,93,94,185,14,15,185,19,20,185,22,22,185,29,29,185,31,31,185,39,39,185,42,42,185,45,45,185,48,48,185,51,51,185,54,54,185,57,57,185,75,76,185,82,82,185,86,87,185,93,94,186,13,16,186,19,20,186,23,25,186,29,29,186,31,31,186,39,42,186,45,46,186,48,48,186,50,58,186,60,62,186,75,76,186,81,83,186,87,87,186,93,94,187,76,76,187,93,93,188,76,76,188,93,93,189,77,77,189,92,92,191,261,263,191,266,268,191,274,275,191,288,288,191,290,292,191,295,297,191,299,299,192,15,18,192,262,262,192,267,267,192,275,275,192,287,287,192,291,291,192,296,296,192,300,300,193,14,15,193,18,18,193,36,36,193,77,77,193,83,86,193,90,91,193,262,262,193,267,267,193,275,275,193,287,287,193,291,291,193,296,296,193,300,300,194,14,15,194,32,33,194,76,76,194,82,83,194,86,86,194,91,91,194,262,267,194,271,272,194,275,275,194,277,281,194,286,287,194,291,296,194,300,301,195,14,15,195,20,23,195,25,29,195,31,34,195,36,36,195,39,42,195,44,45,195,47,48,195,51,53,195,76,76,195,82,82,195,91,92,195,262,262,195,267,267,195,270,270,195,273,273,195,275,275,195,278,278,195,281,281,195,286,287,195,291,291,195,296,296,195,300,301,196,14,15,196,20,20,196,23,23,196,26,26,196,29,29,196,32,32,196,36,36,196,39,39,196,42,42,196,45,45,196,48,48,196,50,50,196,53,53,196,75,76,196,82,82,196,91,92,196,262,262,196,267,267,196,270,273,196,275,275,196,278,278,196,281,281,196,286,287,196,291,291,196,296,296,196,300,301,197,14,15,197,20,20,197,23,23,197,26,26,197,29,29,197,32,32,197,36,36,197,39,39,197,42,42,197,45,45,197,48,48,197,50,54,197,75,76,197,82,82,197,91,92,197,262,262,197,267,267,197,270,270,197,275,275,197,278,278,197,281,281,197,286,287,197,291,291,197,296,296,197,300,301,198,14,15,198,20,20,198,23,23,198,26,26,198,29,29,198,32,32,198,36,36,198,39,39,198,42,42,198,45,45,198,48,48,198,50,51,198,75,76,198,82,82,198,91,92,198,261,262,198,267,268,198,270,273,198,275,276,198,278,281,198,286,287,198,290,292,198,295,297,198,300,301,199,15,18,199,21,23,199,25,27,199,29,30,199,32,34,199,36,37,199,39,40,199,42,43,199,45,49,199,51,53,199,75,76,199,82,83,199,86,86,199,91,92,199,278,278,199,287,287,199,299,300,200,75,76,200,83,86,200,91,92,200,278,278,200,287,287,200,299,300,201,76,76,201,91,92,201,277,279,201,288,288,201,299,299,202,76,76,202,91,91,203,77,77,203,90,91];

        var white_alpha_red = _GetRedAsDecimal(255);
        var white_alpha_green = _GetGreenAsDecimal(255);
        var white_alpha_blue = _GetBlueAsDecimal(255);

        var black_alpha_red = _GetRedAsDecimal(0);
        var black_alpha_green = _GetGreenAsDecimal(0);
        var black_alpha_blue = _GetBlueAsDecimal(0);

        var use_black_background = true;
        var stop_at = 4671;

        if (use_black_background)
        {
            ctx.SetSourceRgb(black_alpha_red, black_alpha_green, black_alpha_blue);
        }
        else
        {
            ctx.SetSourceRgb(white_alpha_red, white_alpha_green, white_alpha_blue);
        }
        ctx.Rectangle(0, 0, 318 * _XScaleFactor, 212 * _YScaleFactor);
        ctx.Fill();
        
        if (use_black_background)
        {
            ctx.SetSourceRgb(white_alpha_red, white_alpha_green, white_alpha_blue);
        }
        else
        {
            ctx.SetSourceRgb(black_alpha_red, black_alpha_green, black_alpha_blue);
        }
        for (int i = 0; i <= stop_at; i += 3)
        {
            var y_start = rects[i] * _YScaleFactor;
            var x_start = rects[i + 1] * _XScaleFactor;
            var x_end = rects[i + 2] * _XScaleFactor;
            ctx.Rectangle(x_start, y_start, ((x_end - x_start) + _XScaleFactor), _YScaleFactor);
            ctx.Fill();
        }
    }
    public static int GetWinWidth()
    {
        var display = Gdk.Display.GetDefault();
        if (display != null)
        {
            var monitorsModel = display.GetMonitors();
            if (monitorsModel.GetNItems() > 0)
            {
                nint monitorPtr = monitorsModel.GetItem(0); 
                var monitor = ((GObject.Internal.InstanceWrapper.WrapHandle<Gdk.Monitor>(monitorPtr, false) as Gdk.Monitor));
                
                if (monitor != null)
                {
                    
                    var current_width = 0;
                    var current_height = 0;
                    var done = false;
                    while (!done)
                    {
                        if ((current_width + 318) <= monitor.Geometry.Width && (current_height + 212) <=  monitor.Geometry.Height)
                        {
                            current_width += 318;
                            current_height += 212;
                            continue;
                        }
                        return current_width;
                    }
                }
            }
        }

        return 318;
    }
    public static int GetWinHeight()
    {
        var display = Gdk.Display.GetDefault();
        if (display != null)
        {
            var monitorsModel = display.GetMonitors();
            if (monitorsModel.GetNItems() > 0)
            {
                nint monitorPtr = monitorsModel.GetItem(0); 
                
                var monitor = ((GObject.Internal.InstanceWrapper.WrapHandle<Gdk.Monitor>(monitorPtr, false) as Gdk.Monitor));
                
                if (monitor != null)
                {
                    
                    var current_width = 0;
                    var current_height = 0;
                    var done = false;
                    while (!done)
                    {
                        if ((current_width + 318) <= monitor.Geometry.Width && (current_height + 212) <=  monitor.Geometry.Height)
                        {
                            current_width += 318;
                            current_height += 212;
                            continue;
                        }
                        return current_height;
                    }
                }
            }
        }

        return 212;
    }

    public class TextDialogLine()
    {
        public List<List<int>> Words = new List<List<int>>();

        public static TextDialogLine CreateDupe(TextDialogLine d)
        {
            return new TextDialogLine() { Words = d.Words.ToList() };
        }
    }
    public class TextDialogPage
    {
        public List<TextDialogLine> Lines = new List<TextDialogLine>();

        public static TextDialogPage MakeDupe(TextDialogPage pg)
        {
            pg.Lines = pg.Lines.ToList();
            return new TextDialogPage() { Lines = pg.Lines.ToList() };
        }
        
    }
    public class TextDialog()
    {
        public int CurrentPage = 0;
        public System.Action OnFinished = (() => { });
        public List<TextDialogPage> Pages = new List<TextDialogPage>();
        private Context _ctx;

        public void Render(Context ctx)
        {
            var x_offset = 10;
            var y_offset = 10;
            var max_x = 318 - 10;
            var max_y = 212 - 10;
            var wordspace_size = 5;
            var letterspace_size = 2;
            var line_height = 14;
            _ctx = ctx;
            
            ctx.SetSourceRgb(0, 0, 0);
            ctx.Rectangle(0, 0, 318 * _XScaleFactor, 212 * _YScaleFactor);
            ctx.Fill();
            ctx.SetSourceRgb(1, 1, 1);
            
            
            Pages[CurrentPage].Lines.ForEach((l) =>
            {
                var chars = new List<char>();
                l.Words.ForEach((w) =>
                {
                    w.ForEach((w2) =>
                    {
                        chars.Add((char) w2);
                    });
                });
                var test = l.Words.Select((w) => w.Select((i) => ((char)i))).ToList();
                l.Words.ForEach((w) =>
                {
                    w.ForEach((c) =>
                    {
                        RenderChar(c, x_offset, y_offset, 255, 255, 255 ,ctx);
                        x_offset += GetCharacterWidth(c);
                        x_offset += letterspace_size;     
                    });
                    x_offset += wordspace_size;
                });
                x_offset = 10;
                ctx.Fill();
                y_offset += line_height;
            });
        }

        public void Next()
        {
            if (this.CurrentPage == this.Pages.Count - 1)
            {
                this.OnFinished();
                return;
            }

            this.CurrentPage++;
            Render(_ctx);
        }

        public void Prev()
        {
            if (this.CurrentPage > 0)
            {
                this.CurrentPage--;
                Render(_ctx);
            }
        }
    }

    public static TextDialog MakeDialog(List<int> data, System.Action on_finished = null)
    {
        if (on_finished == null)
        {
            on_finished = (() => { });
        }
        var ret = new TextDialog();
        ret.OnFinished = on_finished;
        var page_cnt = 1;
        var x_offset = 10;
        var y_offset = 10;

        var max_x = 318 - 10;
        var max_y = 212 - 10;

        var wordspace_size = 5;
        var letterspace_size = 2;
        var line_height = 14;

        var current_page = new TextDialogPage();
        var current_line = new TextDialogLine();
        var current_words = new List<List<int>>();
        var current_word = new List<int>();
        
        current_page.Lines = new List<TextDialogLine>();

        for (int i = 0; i < data.Count; i++)
        {
            var d = data[i];
            
            if (d == 32)
            {
                current_words.Add(current_word.ToList());
                current_word = new List<int>();
                x_offset += wordspace_size;
                continue;
            }
            if (d != -1)
            {
                var this_width = GetCharacterWidth(d);
                var this_letterspace_size = letterspace_size + 0;
                var new_x = x_offset + this_width;
                if (new_x <= max_x)
                {
                    current_word.Add(d);
                    x_offset += this_width + this_letterspace_size;
                }
                else
                {
                    if (y_offset + line_height <= max_y)
                    {
                        var d_line = new TextDialogLine();
                        d_line.Words = current_words.ToList();
                        var curr_cnt = current_word.Count;
                        current_word = new List<int>();
                        current_words = new List<List<int>>();
                        current_page.Lines.Add(TextDialogLine.CreateDupe(d_line));
                        y_offset += line_height;
                        x_offset = 10;
                        i -= curr_cnt;
                        i--;
                        continue;
                    }
                    else
                    {
                        var d_line = new TextDialogLine();
                        d_line.Words = current_words.ToList();
                        current_page.Lines.Add(TextDialogLine.CreateDupe(d_line));
                        ret.Pages.Add(TextDialogPage.MakeDupe(current_page));
                        y_offset = 10;
                        x_offset = 10;
                        i -= current_word.Count;
                        i--;
                        current_word = new List<int>();
                        current_words = new List<List<int>>();
                        current_page = new TextDialogPage();
                    }
                }
            }
            else
            {
                if (y_offset + line_height <= max_y)
                {
                    var d_line = new TextDialogLine();
                    current_words.Add(current_word);
                    d_line.Words = current_words.ToList();
                    var curr_cnt = current_word.Count;
                    current_word = new List<int>();
                    current_words = new List<List<int>>();
                    current_page.Lines.Add(TextDialogLine.CreateDupe(d_line));
                    y_offset += line_height;
                    x_offset = 10;
                    
                }
                else
                {
                    ret.Pages.Add(TextDialogPage.MakeDupe(current_page));
                    x_offset = 10;
                    y_offset = 10;
                    current_word = new List<int>();
                    current_words = new List<List<int>>();
                    current_page = new TextDialogPage();
                }
            }
            if (i == data.Count - 1)
            {
                var d_line = new TextDialogLine();
                d_line.Words = current_words.ToList();
                var curr_cnt = current_word.Count;
                current_word = new List<int>();
                current_words = new List<List<int>>();
                current_page.Lines.Add(TextDialogLine.CreateDupe(d_line));
                
                ret.Pages.Add(TextDialogPage.MakeDupe(current_page));
            }
            
            
        }
        
        return ret;
    }


    public static int GetXScaleFactor(int width)
    {
        return width / 318;
    }

    public static int GetYScaleFactor(int height)
    {
        return height / 212;
    }
    public static bool MovementAllowed(int scene_num)
        {
            var next_x = -1;
            var next_y = -1;
    
            if (CurrentPlayerDir == 1)
            {
                next_y = CurrentPlayerY - 1;
                next_x = CurrentPlayerX;
            }
    
            if (CurrentPlayerDir == 2)
            {
                next_y = CurrentPlayerY + 1;
                next_x = CurrentPlayerX;
            }
    
            if (CurrentPlayerDir == 3)
            {
                next_y = CurrentPlayerY;
                next_x = CurrentPlayerX - 1;
            }
    
            if (CurrentPlayerDir == 4)
            {
                next_y = CurrentPlayerY;
                next_x = CurrentPlayerX + 1;
            }
    
            int potential_match_idx = -1;
            var negative_item_idx = CurrentForbiddenAllowed.FindIndex((i) => i < 0);
    
            if (negative_item_idx > -1)
            {
                potential_match_idx = CurrentForbiddenAllowed.FindIndex((i) => i == ((next_x * 1000 * 10) + next_y) * -1);
                return (potential_match_idx > -1);
            }
    
            potential_match_idx = CurrentForbiddenAllowed.FindIndex((i) => i == ((next_x * 1000 * 10) + next_y));
            return (potential_match_idx == -1);
        }
        private static Action<int, int, Context, int, int, int> render_asset_0001 = ((int starting_x, int starting_y, Context ctx, int current_alpha_red, int current_alpha_green, int current_alpha_blue) => 
    {
        var alpha_red = _GetRedAsDecimal(current_alpha_red);
        var alpha_green = _GetGreenAsDecimal(current_alpha_green);
        var alpha_blue = _GetBlueAsDecimal(current_alpha_blue);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(starting_x * 53 * _XScaleFactor, starting_y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();

        ctx.SetSourceRgb(black_red, black_green, black_blue);
        if(!_AssetsCache.ContainsKey(1))
        {
            var rects_json = "[1,24,24,1,28,30,2,23,25,2,28,30,3,18,20,3,23,25,3,27,30,3,34,36,4,17,21,4,23,36,5,17,36,6,18,36,7,19,25,7,27,34,8,19,25,8,27,34,9,14,25,9,27,38,10,14,39,11,14,20,11,23,31,11,34,40,12,16,20,12,22,24,12,28,32,12,34,40,13,15,23,13,26,26,13,29,32,13,34,38,14,14,23,14,25,39,15,13,39,16,13,38,17,14,38,18,14,30,18,32,38,19,14,29,19,32,38,20,14,28,20,33,38,21,14,19,21,21,28,21,34,39,22,15,18,22,22,24,22,28,28,22,35,39,23,16,17,23,22,22,23,24,28,23,35,39,24,24,28,25,24,24,25,28,28,26,24,28,27,24,28,28,24,24,28,28,28,29,24,28,30,24,28,31,24,24,31,28,28,32,24,28,33,24,25,33,28,28,34,24,24,34,28,28,35,24,28,36,24,28,37,24,24,37,28,28,38,24,25,38,27,28,39,24,28,40,24,28,41,24,24,41,28,28,42,24,28,43,24,28,44,24,24,44,28,28,45,24,28,46,24,24,46,28,28,47,24,28,48,24,24,48,28,28,49,23,29,50,22,30,51,21,31,52,20,31]";
            _AssetsCache[1] = JsonSerializer.Deserialize<List<int>>(rects_json, JSON_CTX.Default.ListInt32);
        }
        var rects = _AssetsCache[1];
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (starting_y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (starting_x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (starting_x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    });

    private static Action<int, int, Context, int, int, int> render_asset_0002 = ((int starting_x, int starting_y, Context ctx, int current_alpha_red, int current_alpha_green, int current_alpha_blue) => 
    {
        var alpha_red = _GetRedAsDecimal(current_alpha_red);
        var alpha_green = _GetGreenAsDecimal(current_alpha_green);
        var alpha_blue = _GetBlueAsDecimal(current_alpha_blue);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(starting_x * 53 * _XScaleFactor, starting_y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();

        ctx.SetSourceRgb(black_red, black_green, black_blue);
        if(!_AssetsCache.ContainsKey(2))
        {
            var rects_json = "[8,24,33,9,22,25,9,32,35,10,21,22,10,26,30,10,33,33,10,35,36,11,20,21,11,23,33,11,36,37,12,19,20,12,22,34,12,37,38,13,18,19,13,21,35,13,38,38,14,17,18,14,20,36,14,39,39,15,16,17,15,20,37,15,39,40,16,16,17,16,24,38,16,40,40,17,15,17,17,19,23,17,26,38,17,41,41,18,15,16,18,18,25,18,28,39,18,41,42,19,13,15,19,18,26,19,29,40,19,42,42,20,13,14,20,17,28,20,31,40,20,42,42,21,12,14,21,16,29,21,31,40,21,42,43,22,12,13,22,16,30,22,32,41,22,43,43,23,11,13,23,15,30,23,33,41,23,43,43,24,11,13,24,15,31,24,34,41,24,43,43,25,11,12,25,14,23,25,31,32,25,34,41,25,43,43,26,11,12,26,14,21,26,24,30,26,34,41,26,43,44,27,11,11,27,14,20,27,23,32,27,35,41,27,43,44,28,11,11,28,13,20,28,22,33,28,36,41,28,43,45,29,11,11,29,13,19,29,22,35,29,38,41,29,43,43,29,45,45,30,10,11,30,13,13,30,18,19,30,21,36,30,39,40,30,44,45,31,10,11,31,15,16,31,19,19,31,21,37,31,44,45,32,9,10,32,14,17,32,21,39,32,41,44,33,8,9,33,12,18,33,20,44,34,7,8,34,10,18,34,20,24,34,33,39,34,41,45,35,7,7,35,9,15,35,20,22,35,25,31,35,34,39,35,41,47,36,7,14,36,17,22,36,24,32,36,35,38,36,41,47,37,7,13,37,15,21,37,23,33,37,36,38,37,40,47,38,6,12,38,15,21,38,23,34,38,36,38,38,40,48,39,6,12,39,14,20,39,23,34,39,37,38,39,40,48,40,6,11,40,13,20,40,22,35,40,37,38,40,40,48,41,6,11,41,13,20,41,22,35,41,37,38,41,40,49,42,6,10,42,12,20,42,22,35,42,37,38,42,40,49,43,6,10,43,12,20,43,22,35,43,37,38,43,40,49,44,6,10,44,12,19,44,22,35,44,37,38,44,40,49,45,7,8,45,11,19,45,21,35,45,37,38,45,40,49,46,8,9,46,11,19,46,21,34,46,37,38,46,40,48,47,9,34,47,36,38,47,42,45,48,10,34,48,36,36,48,38,43,49,21,34,49,36,42,50,23,36]";
            _AssetsCache[2] = JsonSerializer.Deserialize<List<int>>(rects_json, JSON_CTX.Default.ListInt32);
        }
        var rects = _AssetsCache[2];
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (starting_y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (starting_x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (starting_x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    });

    private static Action<int, int, Context, int, int, int> render_asset_0003 = ((int starting_x, int starting_y, Context ctx, int current_alpha_red, int current_alpha_green, int current_alpha_blue) => 
    {
        var alpha_red = _GetRedAsDecimal(current_alpha_red);
        var alpha_green = _GetGreenAsDecimal(current_alpha_green);
        var alpha_blue = _GetBlueAsDecimal(current_alpha_blue);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(black_red, black_green, black_blue);
        ctx.NewPath();
        ctx.Rectangle(starting_x * 53 * _XScaleFactor, starting_y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        if(!_AssetsCache.ContainsKey(3))
        {
            var rects_json = "[]";
            _AssetsCache[3] = JsonSerializer.Deserialize<List<int>>(rects_json, JSON_CTX.Default.ListInt32);
        }
        var rects = _AssetsCache[3];
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (starting_y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (starting_x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (starting_x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    });

    private static Action<int, int, Context, int, int, int> render_asset_0004 = ((int starting_x, int starting_y, Context ctx, int current_alpha_red, int current_alpha_green, int current_alpha_blue) => 
    {
        var alpha_red = _GetRedAsDecimal(current_alpha_red);
        var alpha_green = _GetGreenAsDecimal(current_alpha_green);
        var alpha_blue = _GetBlueAsDecimal(current_alpha_blue);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(starting_x * 53 * _XScaleFactor, starting_y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();

        ctx.SetSourceRgb(black_red, black_green, black_blue);
        if(!_AssetsCache.ContainsKey(4))
        {
            var rects_json = "[1,27,29,2,25,30,3,25,30,4,24,31,5,23,27,5,29,32,6,22,25,6,27,33,7,22,29,7,31,33,8,22,33,9,22,24,9,26,30,9,32,33,10,22,33,11,22,28,11,30,33,12,22,22,12,24,31,12,33,33,13,22,33,14,22,33,15,22,24,15,26,33,16,22,33,17,22,27,17,29,33,18,22,23,18,25,30,18,32,33,19,22,33,20,22,33,21,22,33,21,39,41,22,22,24,22,26,33,22,37,42,23,22,29,23,31,33,23,37,42,24,22,22,24,24,33,24,37,37,24,39,40,24,42,42,25,22,30,25,32,33,25,37,42,26,22,33,26,37,42,27,22,24,27,26,33,27,36,42,28,22,28,28,30,37,28,39,40,28,42,42,29,22,42,30,22,22,30,24,31,30,33,42,31,22,35,31,37,40,32,22,39,33,22,26,33,28,39,34,11,15,34,22,35,35,11,15,35,22,30,35,32,34,36,11,11,36,13,13,36,15,15,36,22,23,36,25,34,37,11,16,37,22,28,37,30,34,38,11,16,38,22,31,38,33,34,39,10,14,39,16,16,39,22,25,39,27,34,40,10,11,40,13,34,41,10,17,41,19,34,42,10,14,42,16,22,42,24,31,42,33,34,43,10,19,43,21,28,43,30,34,44,11,34,45,21,34,46,21,25,46,27,34,47,22,34,48,22,25,48,27,28,48,30,31,48,33,34,49,22,34,50,22,34,51,22,24,51,26,34,52,22,29,52,31,34]";
            _AssetsCache[4] = JsonSerializer.Deserialize<List<int>>(rects_json, JSON_CTX.Default.ListInt32);
        }
        var rects = _AssetsCache[4];
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (starting_y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (starting_x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (starting_x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    });

    private static Action<int, int, Context, int, int, int> render_asset_0005 = ((int starting_x, int starting_y, Context ctx, int current_alpha_red, int current_alpha_green, int current_alpha_blue) => 
    {
        var alpha_red = _GetRedAsDecimal(current_alpha_red);
        var alpha_green = _GetGreenAsDecimal(current_alpha_green);
        var alpha_blue = _GetBlueAsDecimal(current_alpha_blue);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(starting_x * 53 * _XScaleFactor, starting_y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();

        ctx.SetSourceRgb(black_red, black_green, black_blue);
        if(!_AssetsCache.ContainsKey(5))
        {
            var rects_json = "[]";
            _AssetsCache[5] = JsonSerializer.Deserialize<List<int>>(rects_json, JSON_CTX.Default.ListInt32);
        }
        var rects = _AssetsCache[5];
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (starting_y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (starting_x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (starting_x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    });

    static void RenderAsset(int asset_num, int starting_x, int starting_y, Context ctx, int current_alpha_red, int current_alpha_green, int current_alpha_blue)
    {
        if(asset_num == 1)
        {
            render_asset_0001(starting_x, starting_y, ctx, current_alpha_red, current_alpha_green, current_alpha_blue);
            return;
        }
        if(asset_num == 2)
        {
            render_asset_0002(starting_x, starting_y, ctx, current_alpha_red, current_alpha_green, current_alpha_blue);
            return;
        }
        if(asset_num == 3)
        {
            render_asset_0003(starting_x, starting_y, ctx, current_alpha_red, current_alpha_green, current_alpha_blue);
            return;
        }
        if(asset_num == 4)
        {
            render_asset_0004(starting_x, starting_y, ctx, current_alpha_red, current_alpha_green, current_alpha_blue);
            return;
        }
        if(asset_num == 5)
        {
            render_asset_0005(starting_x, starting_y, ctx, current_alpha_red, current_alpha_green, current_alpha_blue);
            return;
        }
    }

    
      public static void  Render97(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,2,1,6,1,1,8,3,1,9,2,1,10,1,2,5,1,2,8,1,2,10,1,3,5,1,3,8,1,3,10,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render98(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,2,2,6,1,2,10,1,3,5,1,3,10,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render99(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,6,4,1,7,3,1,8,2,1,9,1,2,5,2,2,6,1,2,9,2,2,10,1,3,5,1,3,10,1,4,5,1,4,10,1,5,6,1,5,10,1];

    for(int i = 0; i < 42; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render100(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,7,2,0,8,1,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,1,2,10,1,3,5,1,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,8,5,4,7,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 84; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render101(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,8,1,1,6,4,1,7,3,1,8,2,1,9,1,2,5,1,2,7,1,2,9,2,2,10,1,3,5,1,3,7,1,3,10,1,4,5,3,4,6,2,4,7,1,4,10,1,5,6,2,5,7,1,5,9,2,5,10,1];

    for(int i = 0; i < 60; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render102(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,1,1,10,1,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,8,3,4,7,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,3,1,4,5,1,4,10,1,5,3,1,5,5,1,5,10,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render103(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,11,1,1,5,8,1,6,7,1,7,6,1,8,5,1,9,4,1,10,3,1,11,2,1,12,1,2,5,1,2,8,1,2,10,1,2,12,1,3,5,1,3,8,1,3,10,1,3,12,1,4,4,5,4,5,4,4,6,3,4,7,2,4,8,1,4,10,1,4,12,1,5,4,1,5,6,2,5,7,1,5,10,3,5,11,2,5,12,1,6,11,1];

    for(int i = 0; i < 93; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render104(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,2,2,6,1,3,5,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render105(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,1,1,10,1,2,5,1,2,10,1,3,2,2,3,3,1,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,2,2,4,3,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,10,1];

    for(int i = 0; i < 63; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render106(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,1,1,12,1,2,5,1,2,12,1,3,2,2,3,3,1,3,5,8,3,6,7,3,7,6,3,8,5,3,9,4,3,10,3,3,11,2,3,12,1,4,2,2,4,3,1,4,5,8,4,6,7,4,7,6,4,8,5,4,9,4,4,10,3,4,11,2,4,12,1];

    for(int i = 0; i < 72; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render107(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,7,2,2,8,1,3,6,3,3,7,2,3,8,1,4,5,2,4,6,1,4,8,3,4,9,2,4,10,1,5,5,1,5,9,2,5,10,1,6,10,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render108(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,1,1,10,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,8,3,4,7,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,10,1,5,10,1];

    for(int i = 0; i < 60; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render109(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,6,0,6,5,0,7,4,0,8,3,0,9,2,0,10,1,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,1,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,5,1,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 78; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render110(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,2,2,6,1,3,5,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 60; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render111(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,7,2,0,8,1,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,1,2,10,1,3,5,1,3,10,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render112(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,8,1,6,7,1,7,6,1,8,5,1,9,4,1,10,3,1,11,2,1,12,1,2,5,2,2,6,1,2,10,1,3,5,1,3,10,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render113(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,7,2,0,8,1,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,1,2,10,1,3,5,1,3,10,1,4,5,8,4,6,7,4,7,6,4,8,5,4,9,4,4,10,3,4,11,2,4,12,1,5,5,8,5,6,7,5,7,6,5,8,5,5,9,4,5,10,3,5,11,2,5,12,1];

    for(int i = 0; i < 84; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render114(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,1,1,10,1,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,5,2,4,6,1,4,10,1,5,5,1,5,10,1];

    for(int i = 0; i < 57; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render115(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,3,1,6,2,1,7,1,1,9,2,1,10,1,2,5,4,2,6,3,2,7,2,2,8,1,2,10,1,3,5,1,3,7,2,3,8,1,3,10,1,4,5,1,4,7,4,4,8,3,4,9,2,4,10,1,5,5,1,5,8,2,5,9,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render116(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,1,1,5,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,8,3,4,7,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,5,1,4,10,1,5,5,1,5,10,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render117(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,9,2,2,10,1,3,10,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 63; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render118(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,1,1,5,4,1,6,3,1,7,2,1,8,1,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,9,2,3,10,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,5,3,5,6,2,5,7,1];

    for(int i = 0; i < 63; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render119(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,5,0,6,4,0,7,3,0,8,2,0,9,1,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,5,3,3,6,2,3,7,1,4,8,3,4,9,2,4,10,1,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1,6,5,1];

    for(int i = 0; i < 90; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render120(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,1,0,10,1,1,5,2,1,6,1,1,9,2,1,10,1,2,5,5,2,6,4,2,7,3,2,8,2,2,9,1,3,6,4,3,7,3,3,8,2,3,9,1,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,5,1,5,10,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render121(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,1,1,5,3,1,6,2,1,7,1,1,12,1,2,6,7,2,7,6,2,8,5,2,9,4,2,10,3,2,11,2,2,12,1,3,8,4,3,9,3,3,10,2,3,11,1,4,5,5,4,6,4,4,7,3,4,8,2,4,9,1,5,5,2,5,6,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render122(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,5,1,1,9,2,1,10,1,2,5,1,2,8,3,2,9,2,2,10,1,3,5,4,3,6,3,3,7,2,3,8,1,3,10,1,4,5,3,4,6,2,4,7,1,4,10,1,5,5,2,5,6,1,5,10,1];

    for(int i = 0; i < 57; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render65(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,9,2,0,10,1,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,6,2,4,5,2,5,4,2,6,3,2,7,2,2,8,1,3,3,3,3,4,2,3,5,1,3,8,1,4,3,7,4,4,6,4,5,5,4,6,4,4,7,3,4,8,2,4,9,1,5,7,4,5,8,3,5,9,2,5,10,1,6,10,1];

    for(int i = 0; i < 90; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render66(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,1,3,6,1,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,4,2,5,5,1,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 96; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render67(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,6,2,0,7,1,1,4,6,1,5,5,1,6,4,1,7,3,1,8,2,1,9,1,2,3,2,2,4,1,2,9,2,2,10,1,3,3,1,3,10,1,4,3,2,4,4,1,4,9,2,4,10,1,5,4,1,5,9,1];

    for(int i = 0; i < 60; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render68(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,1,2,10,1,3,3,1,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,4,6,5,5,5,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 78; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render69(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,1,3,6,1,3,10,1,4,3,1,4,6,1,4,10,1,5,3,1,5,6,1,5,10,1];

    for(int i = 0; i < 75; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render70(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,1,3,6,1,4,3,1,4,6,1,5,3,1,5,6,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render71(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,4,0,6,3,0,7,2,0,8,1,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,2,2,4,1,2,9,2,2,10,1,3,3,1,3,7,1,3,10,1,4,3,2,4,4,1,4,7,4,4,8,3,4,9,2,4,10,1,5,4,1,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 87; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render72(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,6,1,3,6,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,8,5,4,7,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 78; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render73(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,1,1,10,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,8,3,4,7,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,3,1,4,10,1,5,3,1,5,10,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render74(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,9,1,1,3,1,1,9,2,1,10,1,2,3,1,2,10,1,3,3,1,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,7,5,4,6,5,5,5,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render75(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,6,3,2,7,2,2,8,1,3,5,4,3,6,3,3,7,2,3,8,1,4,3,3,4,4,2,4,5,1,4,7,4,4,8,3,4,9,2,4,10,1,5,3,2,5,4,1,5,9,2,5,10,1,6,3,1,6,10,1];

    for(int i = 0; i < 84; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render76(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,10,1,4,10,1,5,10,1];

    for(int i = 0; i < 57; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render77(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,3,8,0,4,7,0,5,6,0,6,5,0,7,4,0,8,3,0,9,2,0,10,1,1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,4,2,4,3,2,5,2,2,6,1,3,5,3,3,6,2,3,7,1,4,3,3,4,4,2,4,5,1,5,3,8,5,4,7,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 102; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render78(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,4,2,4,3,2,5,2,2,6,1,3,5,5,3,6,4,3,7,3,3,8,2,3,9,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,8,5,4,7,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 99; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render79(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,4,0,6,3,0,7,2,0,8,1,1,3,7,1,4,6,1,5,5,1,6,4,1,7,3,1,8,2,1,9,1,2,3,1,2,10,1,3,3,1,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,4,6,5,5,5,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 87; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render80(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,1,3,7,1,4,3,5,4,4,4,4,5,3,4,6,2,4,7,1,5,4,3,5,5,2,5,6,1];

    for(int i = 0; i < 78; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render81(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,4,0,6,3,0,7,2,0,8,1,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,1,2,10,1,3,3,1,3,10,3,3,11,2,3,12,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,4,12,1,5,4,6,5,5,5,5,6,4,5,7,3,5,8,2,5,9,1,5,12,1];

    for(int i = 0; i < 99; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render82(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,1,3,7,2,3,8,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,4,4,5,5,3,5,6,2,5,7,1,5,9,2,5,10,1];

    for(int i = 0; i < 99; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render83(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,10,1,1,3,4,1,4,3,1,5,2,1,6,1,1,9,2,1,10,1,2,3,2,2,4,1,2,6,1,2,10,1,3,3,1,3,6,2,3,7,1,3,10,1,4,3,1,4,7,4,4,8,3,4,9,2,4,10,1,5,3,2,5,4,1,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 75; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render84(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,3,1,1,3,1,2,3,8,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,3,8,3,4,7,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,3,1,5,3,1];

    for(int i = 0; i < 60; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render85(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,9,2,2,10,1,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,7,5,4,6,5,5,5,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 78; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render86(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,3,2,0,4,1,1,3,6,1,4,5,1,5,4,1,6,3,1,7,2,1,8,1,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,8,3,3,9,2,3,10,1,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,4,5,4,3,5,5,2,5,6,1,6,3,1];

    for(int i = 0; i < 87; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render87(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,3,8,0,4,7,0,5,6,0,6,5,0,7,4,0,8,3,0,9,2,0,10,1,1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,5,3,3,6,2,3,7,1,4,7,4,4,8,3,4,9,2,4,10,1,5,3,8,5,4,7,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1,6,3,1];

    for(int i = 0; i < 114; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render88(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,3,1,0,10,1,1,3,3,1,4,2,1,5,1,1,8,3,1,9,2,1,10,1,2,4,6,2,5,5,2,6,4,2,7,3,2,8,2,2,9,1,3,5,4,3,6,3,3,7,2,3,8,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,2,5,4,1,5,9,2,5,10,1,6,10,1];

    for(int i = 0; i < 93; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render89(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,3,1,1,3,3,1,4,2,1,5,1,2,4,7,2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,3,4,4,4,3,4,5,2,4,6,1,5,3,2,5,4,1,6,3,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render90(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,10,1,1,3,1,1,8,3,1,9,2,1,10,1,2,3,1,2,7,4,2,8,3,2,9,2,2,10,1,3,3,1,3,5,3,3,6,2,3,7,1,3,10,1,4,3,4,4,4,3,4,5,2,4,6,1,4,10,1,5,3,2,5,4,1,5,10,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render32(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

int[] rects = [];

    for(int i = 0; i < 0; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render33(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [2,3,3,2,4,2,2,5,1,2,9,2,2,10,1,3,3,5,3,4,4,3,5,3,3,6,2,3,7,1,3,9,2,3,10,1];

    for(int i = 0; i < 36; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render64(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,6,3,0,7,2,0,8,1,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,1,2,6,3,2,7,2,2,8,1,2,11,1,3,3,1,3,5,5,3,6,4,3,7,3,3,8,2,3,9,1,3,11,1,4,3,1,4,5,1,4,9,1,4,11,1,5,4,6,5,5,5,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 96; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render35(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,1,0,8,1,1,5,1,1,7,4,1,8,3,1,9,2,1,10,1,2,3,7,2,4,6,2,5,5,2,6,4,2,7,3,2,8,2,2,9,1,3,3,1,3,8,3,3,9,2,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,3,5,4,2,5,5,1,5,8,1,6,5,1];

    for(int i = 0; i < 93; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render36(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,10,1,1,3,4,1,4,3,1,5,2,1,6,1,1,9,2,1,10,1,2,3,2,2,4,1,2,6,1,2,10,1,3,2,10,3,3,9,3,4,8,3,5,7,3,6,6,3,7,5,3,8,4,3,9,3,3,10,2,3,11,1,4,3,1,4,7,1,4,9,2,4,10,1,5,3,2,5,4,1,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 90; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render37(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,3,4,0,4,3,0,5,2,0,6,1,0,10,1,1,3,1,1,6,1,1,8,3,1,9,2,1,10,1,2,3,4,2,4,3,2,5,2,2,6,1,2,8,1,3,4,2,3,5,1,3,7,4,3,8,3,3,9,2,3,10,1,4,4,2,4,5,1,4,7,1,4,10,1,5,3,2,5,4,1,5,7,4,5,8,3,5,9,2,5,10,1,6,3,1,6,8,2,6,9,1];

    for(int i = 0; i < 102; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render94(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,7,1,1,5,3,1,6,2,1,7,1,2,3,3,2,4,2,2,5,1,3,3,2,3,4,1,4,3,4,4,4,3,4,5,2,4,6,1,5,6,2,5,7,1];

    for(int i = 0; i < 45; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render38(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,8,2,0,9,1,1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,3,1,2,6,2,2,7,1,2,10,1,3,3,1,3,7,4,3,8,3,3,9,2,3,10,1,4,3,2,4,4,1,4,7,4,4,8,3,4,9,2,4,10,1,5,7,4,5,8,3,5,9,2,5,10,1,6,10,1];

    for(int i = 0; i < 90; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render42(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,7,1,1,7,1,1,9,1,2,7,3,2,8,2,2,9,1,3,5,4,3,6,3,3,7,2,3,8,1,4,7,3,4,8,2,4,9,1,5,6,2,5,7,1];

    for(int i = 0; i < 45; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render40(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [2,5,6,2,6,5,2,7,4,2,8,3,2,9,2,2,10,1,3,4,2,3,5,1,3,10,2,3,11,1,4,3,1,4,12,1,5,3,1,5,12,1];

    for(int i = 0; i < 42; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render41(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,1,1,12,1,2,3,2,2,4,1,2,11,2,2,12,1,3,4,8,3,5,7,3,6,6,3,7,5,3,8,4,3,9,3,3,10,2,3,11,1,4,6,4,4,7,3,4,8,2,4,9,1];

    for(int i = 0; i < 54; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render45(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,7,1,2,7,1,3,7,1,4,7,1];

    for(int i = 0; i < 12; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render95(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,12,1,2,12,1,3,12,1,4,12,1,5,12,1];

    for(int i = 0; i < 15; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render61(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,6,1,1,8,1,2,6,1,2,8,1,3,6,1,3,8,1,4,6,1,4,8,1,5,6,1,5,8,1];

    for(int i = 0; i < 30; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render43(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,7,1,2,7,1,3,5,5,3,6,4,3,7,3,3,8,2,3,9,1,4,7,1,5,7,1];

    for(int i = 0; i < 27; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render60(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,6,3,1,7,2,1,8,1,2,6,1,2,8,1,3,5,2,3,6,1,3,8,2,3,9,1,4,5,1,4,9,1,5,4,2,5,5,1,5,9,2,5,10,1];

    for(int i = 0; i < 45; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render62(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,4,2,1,5,1,1,9,2,1,10,1,2,5,2,2,6,1,2,8,2,2,9,1,3,5,2,3,6,1,3,8,2,3,9,1,4,6,3,4,7,2,4,8,1,5,7,1];

    for(int i = 0; i < 48; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render44(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [2,9,4,2,10,3,2,11,2,2,12,1,3,9,3,3,10,2,3,11,1,4,9,1];

    for(int i = 0; i < 24; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render46(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [2,9,2,2,10,1,3,9,2,3,10,1,4,10,1];

    for(int i = 0; i < 15; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render63(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,2,1,4,1,2,3,1,2,6,2,2,7,1,2,9,2,2,10,1,3,3,1,3,6,2,3,7,1,3,9,2,3,10,1,4,3,4,4,4,3,4,5,2,4,6,1,5,4,2,5,5,1];

    for(int i = 0; i < 54; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render47(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,11,2,1,12,1,2,8,5,2,9,4,2,10,3,2,11,2,2,12,1,3,5,5,3,6,4,3,7,3,3,8,2,3,9,1,4,3,4,4,4,3,4,5,2,4,6,1,5,3,1];

    for(int i = 0; i < 51; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render92(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,2,1,4,1,2,3,5,2,4,4,2,5,3,2,6,2,2,7,1,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,9,4,4,10,3,4,11,2,4,12,1,5,12,1];

    for(int i = 0; i < 51; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render91(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [2,3,10,2,4,9,2,5,8,2,6,7,2,7,6,2,8,5,2,9,4,2,10,3,2,11,2,2,12,1,3,3,1,3,12,1,4,3,1,4,12,1,5,3,1,5,12,1];

    for(int i = 0; i < 48; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render93(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,1,1,12,1,2,3,1,2,12,1,3,3,10,3,4,9,3,5,8,3,6,7,3,7,6,3,8,5,3,9,4,3,10,3,3,11,2,3,12,1,4,3,10,4,4,9,4,5,8,4,6,7,4,7,6,4,8,5,4,9,4,4,10,3,4,11,2,4,12,1];

    for(int i = 0; i < 72; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render123(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,7,1,2,3,2,2,4,1,2,7,1,2,10,3,2,11,2,2,12,1,3,3,4,3,4,3,3,5,2,3,6,1,3,8,5,3,9,4,3,10,3,3,11,2,3,12,1,4,3,1,4,6,1,4,8,1,4,12,1,5,3,1,5,12,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render125(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,1,1,12,1,2,3,1,2,6,1,2,8,2,2,9,1,2,12,1,3,3,10,3,4,9,3,5,8,3,6,7,3,7,6,3,8,5,3,9,4,3,10,3,3,11,2,3,12,1,4,7,1,5,7,1];

    for(int i = 0; i < 57; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render124(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [3,3,10,3,4,9,3,5,8,3,6,7,3,7,6,3,8,5,3,9,4,3,10,3,3,11,2,3,12,1];

    for(int i = 0; i < 30; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render34(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,4,1,4,3,1,5,2,1,6,1,2,3,4,2,4,3,2,5,2,2,6,1,4,3,4,4,4,3,4,5,2,4,6,1];

    for(int i = 0; i < 36; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render58(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [2,5,2,2,6,1,2,9,2,2,10,1,3,5,2,3,6,1,3,9,2,3,10,1,4,6,1,4,10,1];

    for(int i = 0; i < 30; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render59(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [2,5,2,2,6,1,2,9,4,2,10,3,2,11,2,2,12,1,3,5,2,3,6,1,3,9,3,3,10,2,3,11,1,4,6,1,4,9,1];

    for(int i = 0; i < 39; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render48(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,4,0,6,3,0,7,2,0,8,1,1,3,7,1,4,6,1,5,5,1,6,4,1,7,3,1,8,2,1,9,1,2,3,1,2,10,1,3,3,1,3,6,2,3,7,1,3,10,1,4,3,2,4,4,1,4,9,2,4,10,1,5,4,6,5,5,5,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 81; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render49(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,1,1,4,2,1,5,1,1,10,1,2,3,2,2,4,1,2,10,1,3,3,8,3,4,7,3,5,6,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,10,1];

    for(int i = 0; i < 72; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render50(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,4,1,1,3,2,1,4,1,1,9,2,1,10,1,2,3,1,2,8,3,2,9,2,2,10,1,3,3,1,3,7,2,3,8,1,3,10,1,4,3,5,4,4,4,4,5,3,4,6,2,4,7,1,4,10,1,5,4,3,5,5,2,5,6,1,5,10,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render51(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,4,1,1,3,2,1,4,1,1,9,2,1,10,1,2,3,1,2,6,1,2,10,1,3,3,1,3,6,1,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,4,2,5,5,1,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 72; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render52(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,7,2,0,8,1,1,6,3,1,7,2,1,8,1,2,4,3,2,5,2,2,6,1,2,8,1,3,3,3,3,4,2,3,5,1,3,8,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,8,1];

    for(int i = 0; i < 66; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render53(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [1,3,4,1,4,3,1,5,2,1,6,1,1,9,2,1,10,1,2,3,1,2,6,2,2,7,1,2,10,1,3,3,1,3,6,1,3,10,1,4,3,1,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,1,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 69; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render54(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,7,2,0,8,1,1,5,5,1,6,4,1,7,3,1,8,2,1,9,1,2,4,4,2,5,3,2,6,2,2,7,1,2,10,1,3,3,2,3,4,1,3,6,1,3,10,1,4,3,1,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,3,1,5,6,4,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 81; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render55(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,3,3,0,4,2,0,5,1,1,3,3,1,4,2,1,5,1,2,3,1,2,9,2,2,10,1,3,3,1,3,6,5,3,7,4,3,8,3,3,9,2,3,10,1,4,3,6,4,4,5,4,5,4,4,6,3,4,7,2,4,8,1,5,3,3,5,4,2,5,5,1];

    for(int i = 0; i < 72; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render56(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,8,1,1,3,3,1,4,2,1,5,1,1,7,4,1,8,3,1,9,2,1,10,1,2,3,1,2,6,1,2,10,1,3,3,1,3,6,1,3,10,1,4,3,8,4,4,7,4,5,6,4,6,5,4,7,4,4,8,3,4,9,2,4,10,1,5,4,2,5,5,1,5,7,3,5,8,2,5,9,1];

    for(int i = 0; i < 81; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render57(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,5,2,0,6,1,1,3,5,1,4,4,1,5,3,1,6,2,1,7,1,1,10,1,2,3,1,2,7,1,2,10,1,3,3,1,3,7,1,3,9,2,3,10,1,4,3,7,4,4,6,4,5,5,4,6,4,4,7,3,4,8,2,4,9,1,5,4,5,5,5,4,5,6,3,5,7,2,5,8,1];

    for(int i = 0; i < 81; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render39(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [2,3,4,2,4,3,2,5,2,2,6,1,3,3,4,3,4,3,3,5,2,3,6,1];

    for(int i = 0; i < 24; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render10(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

    int[] rects = [0,2,9,0,3,8,0,4,7,0,5,6,0,6,5,0,7,4,0,8,3,0,9,2,0,10,1,1,2,9,1,3,8,1,4,7,1,5,6,1,6,5,1,7,4,1,8,3,1,9,2,1,10,1,2,2,1,2,10,1,3,2,1,3,10,1,4,2,1,4,10,1,5,2,9,5,3,8,5,4,7,5,5,6,5,6,5,5,7,4,5,8,3,5,9,2,5,10,1];

    for(int i = 0; i < 99; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }



  public static void  Render13(int x, int y, int r, int g, int b, Context ctx)
  {
      var r_clr = _GetRedAsDecimal(r);
      var g_clr = _GetGreenAsDecimal(g);
      var b_clr = _GetBlueAsDecimal(b);

      ctx.SetSourceRgb(r_clr, g_clr, b_clr);

int[] rects = [];

    for(int i = 0; i < 0; i += 3)
    {
        var x_start = (rects[i] + x) * _XScaleFactor;
        var y_start = (rects[i + 1] + y) * _YScaleFactor;
        var y_end = y_start + (_YScaleFactor * rects[i + 2]);
        ctx.Rectangle(x_start, y_start, _XScaleFactor, (y_end - y_start));
        ctx.Fill();
    }
  }




  public static int GetCharacterWidth(int char_code)
  {
    var char_width_mapping = new Dictionary<int, int>()
    {
        {97, 6}, 
        {98, 6}, 
        {99, 6}, 
        {100, 6}, 
        {101, 6}, 
        {102, 6}, 
        {103, 7}, 
        {104, 6}, 
        {105, 6}, 
        {106, 5}, 
        {107, 7}, 
        {108, 6}, 
        {109, 6}, 
        {110, 6}, 
        {111, 6}, 
        {112, 6}, 
        {113, 6}, 
        {114, 6}, 
        {115, 6}, 
        {116, 6}, 
        {117, 6}, 
        {118, 6}, 
        {119, 7}, 
        {120, 6}, 
        {121, 6}, 
        {122, 6}, 
        {65, 7}, 
        {66, 6}, 
        {67, 6}, 
        {68, 6}, 
        {69, 6}, 
        {70, 6}, 
        {71, 6}, 
        {72, 6}, 
        {73, 6}, 
        {74, 6}, 
        {75, 7}, 
        {76, 6}, 
        {77, 6}, 
        {78, 6}, 
        {79, 6}, 
        {80, 6}, 
        {81, 6}, 
        {82, 6}, 
        {83, 6}, 
        {84, 6}, 
        {85, 6}, 
        {86, 7}, 
        {87, 7}, 
        {88, 7}, 
        {89, 7}, 
        {90, 6}, 
        {32, 5}, 
        {33, 4}, 
        {64, 6}, 
        {35, 7}, 
        {36, 6}, 
        {37, 7}, 
        {94, 6}, 
        {38, 7}, 
        {42, 6}, 
        {40, 6}, 
        {41, 5}, 
        {45, 5}, 
        {95, 6}, 
        {61, 6}, 
        {43, 6}, 
        {60, 6}, 
        {62, 6}, 
        {44, 5}, 
        {46, 5}, 
        {63, 6}, 
        {47, 6}, 
        {92, 6}, 
        {91, 6}, 
        {93, 5}, 
        {123, 6}, 
        {125, 6}, 
        {124, 4}, 
        {34, 5}, 
        {58, 5}, 
        {59, 5}, 
        {48, 6}, 
        {49, 6}, 
        {50, 6}, 
        {51, 6}, 
        {52, 6}, 
        {53, 6}, 
        {54, 6}, 
        {55, 6}, 
        {56, 6}, 
        {57, 6}, 
        {39, 4}, 
        {10, 6}, 
        {13, 5}};

        return char_width_mapping[char_code];
  }
  public static void RenderChar(int char_code, int x, int y, int r, int g, int b, Context ctx)
  {
    if(char_code == 97)
    {
        Render97(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 98)
    {
        Render98(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 99)
    {
        Render99(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 100)
    {
        Render100(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 101)
    {
        Render101(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 102)
    {
        Render102(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 103)
    {
        Render103(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 104)
    {
        Render104(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 105)
    {
        Render105(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 106)
    {
        Render106(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 107)
    {
        Render107(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 108)
    {
        Render108(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 109)
    {
        Render109(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 110)
    {
        Render110(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 111)
    {
        Render111(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 112)
    {
        Render112(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 113)
    {
        Render113(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 114)
    {
        Render114(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 115)
    {
        Render115(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 116)
    {
        Render116(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 117)
    {
        Render117(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 118)
    {
        Render118(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 119)
    {
        Render119(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 120)
    {
        Render120(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 121)
    {
        Render121(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 122)
    {
        Render122(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 65)
    {
        Render65(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 66)
    {
        Render66(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 67)
    {
        Render67(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 68)
    {
        Render68(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 69)
    {
        Render69(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 70)
    {
        Render70(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 71)
    {
        Render71(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 72)
    {
        Render72(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 73)
    {
        Render73(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 74)
    {
        Render74(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 75)
    {
        Render75(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 76)
    {
        Render76(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 77)
    {
        Render77(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 78)
    {
        Render78(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 79)
    {
        Render79(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 80)
    {
        Render80(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 81)
    {
        Render81(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 82)
    {
        Render82(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 83)
    {
        Render83(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 84)
    {
        Render84(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 85)
    {
        Render85(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 86)
    {
        Render86(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 87)
    {
        Render87(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 88)
    {
        Render88(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 89)
    {
        Render89(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 90)
    {
        Render90(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 32)
    {
        Render32(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 33)
    {
        Render33(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 64)
    {
        Render64(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 35)
    {
        Render35(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 36)
    {
        Render36(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 37)
    {
        Render37(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 94)
    {
        Render94(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 38)
    {
        Render38(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 42)
    {
        Render42(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 40)
    {
        Render40(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 41)
    {
        Render41(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 45)
    {
        Render45(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 95)
    {
        Render95(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 61)
    {
        Render61(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 43)
    {
        Render43(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 60)
    {
        Render60(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 62)
    {
        Render62(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 44)
    {
        Render44(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 46)
    {
        Render46(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 63)
    {
        Render63(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 47)
    {
        Render47(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 92)
    {
        Render92(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 91)
    {
        Render91(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 93)
    {
        Render93(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 123)
    {
        Render123(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 125)
    {
        Render125(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 124)
    {
        Render124(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 34)
    {
        Render34(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 58)
    {
        Render58(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 59)
    {
        Render59(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 48)
    {
        Render48(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 49)
    {
        Render49(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 50)
    {
        Render50(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 51)
    {
        Render51(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 52)
    {
        Render52(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 53)
    {
        Render53(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 54)
    {
        Render54(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 55)
    {
        Render55(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 56)
    {
        Render56(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 57)
    {
        Render57(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 39)
    {
        Render39(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 10)
    {
        Render10(x, y, r, g, b, ctx);
        return;
    }
    if(char_code == 13)
    {
        Render13(x, y, r, g, b, ctx);
        return;
    }
  }


    public static Dictionary<int, List<int>> InitialDialogs = new Dictionary<int, List<int>>()
    {
        {
            1,
             new List<int>(){65,32,108,111,110,103,32,116,105,109,101,32,97,103,111,44,32,69,97,114,116,104,32,104,97,100,32,102,111,117,114,32,109,111,111,110,115,32,97,110,100,32,112,101,111,112,108,101,32,116,114,97,118,101,108,101,100,32,102,114,101,101,108,121,32,98,101,116,119,101,101,110,32,109,111,111,110,115,32,97,110,100,32,69,97,114,116,104,46,32,-1,32,-1,32,-1,32,84,104,101,32,112,101,111,112,108,101,32,101,120,99,104,97,110,103,101,100,32,105,110,32,99,111,109,109,101,114,99,101,32,97,110,100,32,115,104,97,114,101,100,32,99,117,108,116,117,114,101,46,32,70,114,101,101,32,116,114,97,100,101,32,98,101,116,119,101,101,110,32,116,104,101,32,116,101,114,114,101,115,116,114,105,97,108,32,97,110,100,32,108,117,110,97,114,32,102,111,108,107,32,103,97,118,101,32,98,105,114,116,104,32,116,111,32,97,32,104,101,97,108,116,104,121,32,101,99,111,110,111,109,121,44,32,99,114,101,97,116,105,110,103,32,97,32,103,111,108,100,101,110,32,97,103,101,32,119,111,114,116,104,121,32,111,102,32,114,101,109,101,109,98,101,114,97,110,99,101,46,32,65,108,108,32,103,105,108,100,101,100,32,97,103,101,115,32,101,118,101,110,116,117,97,108,108,121,32,102,97,99,101,32,100,97,110,103,101,114,44,32,97,110,100,32,110,111,119,32,115,117,99,104,32,97,32,116,105,109,101,32,119,97,115,32,110,101,97,114,46,32,84,104,101,114,101,32,119,97,115,32,97,99,99,101,110,116,117,97,116,101,100,32,103,97,108,97,99,116,105,99,32,115,104,105,102,116,105,110,103,32,97,110,100,32,115,112,105,110,110,105,110,103,44,32,111,114,98,105,116,115,32,119,101,114,101,32,117,110,115,116,97,98,108,101,32,97,110,100,32,105,110,115,116,97,98,105,108,105,116,121,32,116,104,114,101,97,116,101,110,101,100,32,99,114,111,112,115,32,97,110,100,32,101,118,101,110,32,108,105,102,101,32,105,116,115,101,108,102,46,32,83,101,97,115,111,110,115,32,98,101,99,97,109,101,32,116,111,111,32,112,111,108,97,114,105,122,101,100,32,97,115,32,116,104,101,32,109,111,111,110,115,32,100,114,105,102,116,101,100,32,97,112,97,114,116,32,102,114,111,109,32,101,97,99,104,32,111,116,104,101,114,46,32,82,117,109,111,114,32,115,112,111,107,101,32,111,102,32,111,110,101,32,119,104,111,32,119,111,117,108,100,32,111,110,101,32,100,97,121,32,114,101,115,116,111,114,101,32,98,97,108,97,110,99,101,32,119,104,101,110,32,116,104,101,32,116,105,109,101,32,119,97,115,32,110,101,101,100,101,100,46,32,65,99,99,111,114,100,105,110,103,32,116,111,32,108,101,103,101,110,100,44,32,116,104,101,114,101,32,119,101,114,101,32,102,111,117,114,32,115,112,101,99,105,97,108,32,103,101,109,115,116,111,110,101,115,44,32,111,110,101,32,102,111,114,32,101,97,99,104,32,111,102,32,116,104,101,32,109,111,111,110,115,46,32,69,97,99,104,32,119,97,115,32,104,105,100,100,101,110,44,32,97,110,100,32,119,104,101,110,32,99,111,109,98,105,110,101,100,44,32,116,104,101,32,112,111,119,101,114,32,111,102,32,98,97,108,97,110,99,101,32,99,111,117,108,100,32,98,101,32,114,101,115,116,111,114,101,100,32,98,121,32,98,114,105,110,103,105,110,103,32,116,104,101,109,32,116,111,32,97,32,115,112,101,99,105,97,108,32,112,108,97,99,101,58,32,84,104,101,32,86,111,108,99,97,110,111,32,111,102,32,73,103,110,105,115,105,111,110,46,32,77,97,110,121,32,104,97,100,32,116,114,97,118,101,108,101,100,32,116,104,101,114,101,32,116,111,32,100,101,116,101,114,109,105,110,101,32,105,102,32,116,104,101,114,101,32,119,97,115,32,105,110,100,101,101,100,32,97,32,115,112,101,99,105,97,108,32,112,108,97,99,101,32,102,111,114,32,116,104,101,115,101,32,101,108,117,115,105,118,101,32,103,101,109,115,116,111,110,101,115,44,32,98,117,116,32,110,111,110,101,32,104,97,100,32,99,111,109,101,32,98,97,99,107,46,32,84,104,101,114,101,32,119,101,114,101,32,102,101,119,32,119,104,111,32,115,116,105,108,108,32,104,97,100,32,102,97,105,116,104,44,32,109,97,110,121,32,116,104,111,117,103,104,116,32,105,116,32,119,97,115,32,115,105,109,112,108,121,32,109,121,116,104,44,32,97,32,114,117,109,111,117,114,44,32,111,114,32,115,111,109,101,116,104,105,110,103,32,116,111,32,100,105,115,109,105,115,115,32,97,115,32,97,32,99,97,109,112,102,105,114,101,32,115,116,111,114,121,46,32,77,111,111,110,32,118,105,115,105,116,111,114,115,32,104,97,100,110,39,116,32,98,101,101,110,32,115,101,101,110,32,102,111,114,32,99,101,110,116,117,114,105,101,115,32,111,110,32,69,97,114,116,104,44,32,98,117,116,32,111,110,101,32,100,97,121,44,32,97,32,118,105,115,105,116,111,114,32,102,101,108,108,32,102,114,111,109,32,116,104,101,32,115,107,121,46,46,46}
        }
    };
    public static List<int> GetAlternateInitialDialogs(int scene_num)
    {
            if(scene_num == 1)
            {
                if(true && true && true)
                {
                    return new List<int>(){71,111,111,100,98,121,101,32,87,111,114,108,100,32,45,32,68,111,110,101};
                }
            }
          return null;
    }

    public static List<int> GetInitialDialog(int scene_num)
    {
        var default_dialog = InitialDialogs[scene_num];
        var alt_dialog = GetAlternateInitialDialogs(scene_num);

        return (alt_dialog != null) ? alt_dialog : default_dialog;
    }
    public static int GetDefaultTileForScene(int scene_num)
    {
        var ret = -1;
        if(scene_num == 1)
        {
            ret = 2;
        }

        if(scene_num == 2)
        {
            ret = 2;
        }

        return ret;
    }


    public static List<int> GetSceneDataForTile_1()
    {
        return new List<int>(){160007,1,170007,1,180006,1,180007,1,180008,1,180009,1,190007,1,200007,1,220009,3,30005,5,30006,5,30007,5,30008,5,30009,5,30010,5,30011,5,30012,5,30013,5,30014,5,40005,5,40006,5,40007,5,40008,5,40009,5,40010,5,40011,5,40012,5,40013,5,40014,5,50005,5,50006,5,50007,5,50008,5,50009,5,50010,5,50011,5,50012,5,50013,5,50014,5,60005,5,60006,5,60007,5,60008,5,60009,5,60010,5,60011,5,60012,5,60013,5,60014,5,70005,5,70006,5,70007,5,70008,5,70009,5,70010,5,70011,5,70012,5,70013,5,70014,5,80005,5,80006,5,80007,5,80008,5,80009,5,80010,5,80011,5,80012,5,80013,5,80014,5,90012,5,90013,5,90014,5,100005,5,100006,5,100007,5,100008,5,100009,5,110005,5,110006,5,110007,5,110008,5,110009,5,110011,5,110012,5,110013,5,110014,5,120005,5,120006,5,120007,5,120008,5,120009,5,120011,5,120012,5,120013,5,120014,5,130005,5,130006,5,130007,5,130008,5,130009,5,130011,5,130012,5,130013,5,130014,5,140013,5,140014,5,150005,5,150006,5,150007,5,150008,5,150009,5,150010,5,150011,5,150013,5,150014,5,160005,5,160006,5,160008,5,160009,5,160010,5,160011,5,160013,5,160014,5,170005,5,170006,5,170008,5,170009,5,170010,5,170011,5,170013,5,170014,5,180005,5,180010,5,180011,5,180013,5,180014,5,190005,5,190006,5,190008,5,190009,5,190010,5,190011,5,190013,5,190014,5,200005,5,200006,5,200008,5,200009,5,200010,5,200011,5,200013,5,200014,5,210005,5,210006,5,210007,5,210011,5,210013,5,210014,5,220005,5,220011,5,220013,5,220014,5,230005,5,230006,5,230007,5,230009,5,230010,5,230011,5,230013,5,230014,5,250005,5,250006,5,250007,5,250008,5,250009,5,250010,5,250011,5,250012,5,250013,5,250014,5,260005,5,260006,5,260007,5,260008,5,260009,5,260010,5,260011,5,260012,5,260013,5,260014,5,270005,5,270006,5,270007,5,270008,5,270009,5,270010,5,270011,5,270012,5,270013,5,270014,5,280005,5,280006,5,280007,5,280008,5,280009,5,280010,5,280011,5,280012,5,280013,5,280014,5,290005,5,290006,5,290007,5,290008,5,290009,5,290010,5,290011,5,290012,5,290013,5,290014,5,300005,5,300006,5,300007,5,300008,5,300009,5,300010,5,300011,5,300012,5,300013,5,300014,5,310005,5,310006,5,310007,5,310008,5,310009,5,310010,5,310011,5,310012,5,310013,5,310014,5,320005,5,320006,5,320007,5,320008,5,320009,5,320010,5,320011,5,320012,5,320013,5,320014,5,330005,5,330006,5,330007,5,330008,5,330009,5,330010,5,330011,5,330012,5,330013,5,330014,5,340005,5,340006,5,340007,5,340008,5,340009,5,340010,5,340011,5,340012,5,340013,5,340014,5,350005,5,350006,5,350007,5,350008,5,350009,5,350010,5,350011,5,350012,5,350013,5,350014,5,360005,5,360006,5,360007,5,360008,5,360009,5,360010,5,360011,5,360012,5,360013,5,360014,5,};
    }

    public static List<int> GetSceneDataForTile_2()
    {
        return new List<int>(){160007,1,170007,1,180006,1,180007,1,180008,1,180009,1,190007,1,200007,1,220009,3,30005,5,30006,5,30007,5,30008,5,30009,5,30010,5,30011,5,30012,5,30013,5,30014,5,40005,5,40006,5,40007,5,40008,5,40009,5,40010,5,40011,5,40012,5,40013,5,40014,5,50005,5,50006,5,50007,5,50008,5,50009,5,50010,5,50011,5,50012,5,50013,5,50014,5,60005,5,60006,5,60007,5,60008,5,60009,5,60010,5,60011,5,60012,5,60013,5,60014,5,70005,5,70006,5,70007,5,70008,5,70009,5,70010,5,70011,5,70012,5,70013,5,70014,5,80005,5,80006,5,80007,5,80008,5,80009,5,80010,5,80011,5,80012,5,80013,5,80014,5,90012,5,90013,5,90014,5,100005,5,100006,5,100007,5,100008,5,100009,5,110005,5,110006,5,110007,5,110008,5,110009,5,110011,5,110012,5,110013,5,110014,5,120005,5,120006,5,120007,5,120008,5,120009,5,120011,5,120012,5,120013,5,120014,5,130005,5,130006,5,130007,5,130008,5,130009,5,130011,5,130012,5,130013,5,130014,5,140013,5,140014,5,150005,5,150006,5,150007,5,150008,5,150009,5,150010,5,150011,5,150013,5,150014,5,160005,5,160006,5,160008,5,160009,5,160010,5,160011,5,160013,5,160014,5,170005,5,170006,5,170008,5,170009,5,170010,5,170011,5,170013,5,170014,5,180005,5,180010,5,180011,5,180013,5,180014,5,190005,5,190006,5,190008,5,190009,5,190010,5,190011,5,190013,5,190014,5,200005,5,200006,5,200008,5,200009,5,200010,5,200011,5,200013,5,200014,5,210005,5,210006,5,210007,5,210011,5,210013,5,210014,5,220005,5,220011,5,220013,5,220014,5,230005,5,230006,5,230007,5,230009,5,230010,5,230011,5,230013,5,230014,5,250005,5,250006,5,250007,5,250008,5,250009,5,250010,5,250011,5,250012,5,250013,5,250014,5,260005,5,260006,5,260007,5,260008,5,260009,5,260010,5,260011,5,260012,5,260013,5,260014,5,270005,5,270006,5,270007,5,270008,5,270009,5,270010,5,270011,5,270012,5,270013,5,270014,5,280005,5,280006,5,280007,5,280008,5,280009,5,280010,5,280011,5,280012,5,280013,5,280014,5,290005,5,290006,5,290007,5,290008,5,290009,5,290010,5,290011,5,290012,5,290013,5,290014,5,300005,5,300006,5,300007,5,300008,5,300009,5,300010,5,300011,5,300012,5,300013,5,300014,5,310005,5,310006,5,310007,5,310008,5,310009,5,310010,5,310011,5,310012,5,310013,5,310014,5,320005,5,320006,5,320007,5,320008,5,320009,5,320010,5,320011,5,320012,5,320013,5,320014,5,330005,5,330006,5,330007,5,330008,5,330009,5,330010,5,330011,5,330012,5,330013,5,330014,5,340005,5,340006,5,340007,5,340008,5,340009,5,340010,5,340011,5,340012,5,340013,5,340014,5,350005,5,350006,5,350007,5,350008,5,350009,5,350010,5,350011,5,350012,5,350013,5,350014,5,360005,5,360006,5,360007,5,360008,5,360009,5,360010,5,360011,5,360012,5,360013,5,360014,5,};
    }


    public static List<int> GetSceneData(int scene_num)
    {
        if(scene_num == 1)
        {
            return GetSceneDataForTile_1();
        }

        if(scene_num == 2)
        {
            return GetSceneDataForTile_2();
        }

        return new List<int>();
    }
    public static void EnterScene(int scene_num)
    {
        _CurrentScene = scene_num;
        CurrentSceneTiles = GetSceneData(scene_num);
    }


        public static List<int> GetForbiddenAllowedTilesForScene(int scene_num)
        {
            // if it's negative, assume mostly forbidden. it means it's allowed. if it's positive, assume mostly forbidden. it's not allowed
            if(scene_num == 1)
            {
                return new List<int>(){-30005,-30006,-30007,-30008,-30009,-30010,-30011,-30012,-30013,-30014,-40005,-40006,-40007,-40008,-40009,-40010,-40011,-40012,-40013,-40014,-50005,-50006,-50007,-50008,-50009,-50010,-50011,-50012,-50013,-50014,-60005,-60006,-60007,-60008,-60009,-60010,-60011,-60012,-60013,-60014,-70005,-70006,-70007,-70008,-70009,-70010,-70011,-70012,-70013,-70014,-80005,-80006,-80007,-80008,-80009,-80010,-80011,-80012,-80013,-80014,-90012,-90013,-90014,-100005,-100006,-100007,-100008,-100009,-110005,-110006,-110007,-110008,-110009,-110011,-110012,-110013,-110014,-120005,-120006,-120007,-120008,-120009,-120011,-120012,-120013,-120014,-130005,-130006,-130007,-130008,-130009,-130011,-130012,-130013,-130014,-140013,-140014,-150005,-150006,-150007,-150008,-150009,-150010,-150011,-150013,-150014,-160005,-160006,-160008,-160009,-160010,-160011,-160013,-160014,-170005,-170006,-170008,-170009,-170010,-170011,-170013,-170014,-180005,-180010,-180011,-180013,-180014,-190005,-190006,-190008,-190009,-190010,-190011,-190013,-190014,-200005,-200006,-200008,-200009,-200010,-200011,-200013,-200014,-210005,-210006,-210007,-210011,-210013,-210014,-220005,-220009,-220011,-220013,-220014,-230005,-230006,-230007,-230009,-230010,-230011,-230013,-230014,-250005,-250006,-250007,-250008,-250009,-250010,-250011,-250012,-250013,-250014,-260005,-260006,-260007,-260008,-260009,-260010,-260011,-260012,-260013,-260014,-270005,-270006,-270007,-270008,-270009,-270010,-270011,-270012,-270013,-270014,-280005,-280006,-280007,-280008,-280009,-280010,-280011,-280012,-280013,-280014,-290005,-290006,-290007,-290008,-290009,-290010,-290011,-290012,-290013,-290014,-300005,-300006,-300007,-300008,-300009,-300010,-300011,-300012,-300013,-300014,-310005,-310006,-310007,-310008,-310009,-310010,-310011,-310012,-310013,-310014,-320005,-320006,-320007,-320008,-320009,-320010,-320011,-320012,-320013,-320014,-330005,-330006,-330007,-330008,-330009,-330010,-330011,-330012,-330013,-330014,-340005,-340006,-340007,-340008,-340009,-340010,-340011,-340012,-340013,-340014,-350005,-350006,-350007,-350008,-350009,-350010,-350011,-350012,-350013,-350014,-360005,-360006,-360007,-360008,-360009,-360010,-360011,-360012,-360013,-360014};
            }

            if(scene_num == 2)
            {
                return new List<int>(){-30005,-30006,-30007,-30008,-30009,-30010,-30011,-30012,-30013,-30014,-40005,-40006,-40007,-40008,-40009,-40010,-40011,-40012,-40013,-40014,-50005,-50006,-50007,-50008,-50009,-50010,-50011,-50012,-50013,-50014,-60005,-60006,-60007,-60008,-60009,-60010,-60011,-60012,-60013,-60014,-70005,-70006,-70007,-70008,-70009,-70010,-70011,-70012,-70013,-70014,-80005,-80006,-80007,-80008,-80009,-80010,-80011,-80012,-80013,-80014,-90012,-90013,-90014,-100005,-100006,-100007,-100008,-100009,-110005,-110006,-110007,-110008,-110009,-110011,-110012,-110013,-110014,-120005,-120006,-120007,-120008,-120009,-120011,-120012,-120013,-120014,-130005,-130006,-130007,-130008,-130009,-130011,-130012,-130013,-130014,-140013,-140014,-150005,-150006,-150007,-150008,-150009,-150010,-150011,-150013,-150014,-160005,-160006,-160008,-160009,-160010,-160011,-160013,-160014,-170005,-170006,-170008,-170009,-170010,-170011,-170013,-170014,-180005,-180010,-180011,-180013,-180014,-190005,-190006,-190008,-190009,-190010,-190011,-190013,-190014,-200005,-200006,-200008,-200009,-200010,-200011,-200013,-200014,-210005,-210006,-210007,-210011,-210013,-210014,-220005,-220009,-220011,-220013,-220014,-230005,-230006,-230007,-230009,-230010,-230011,-230013,-230014,-250005,-250006,-250007,-250008,-250009,-250010,-250011,-250012,-250013,-250014,-260005,-260006,-260007,-260008,-260009,-260010,-260011,-260012,-260013,-260014,-270005,-270006,-270007,-270008,-270009,-270010,-270011,-270012,-270013,-270014,-280005,-280006,-280007,-280008,-280009,-280010,-280011,-280012,-280013,-280014,-290005,-290006,-290007,-290008,-290009,-290010,-290011,-290012,-290013,-290014,-300005,-300006,-300007,-300008,-300009,-300010,-300011,-300012,-300013,-300014,-310005,-310006,-310007,-310008,-310009,-310010,-310011,-310012,-310013,-310014,-320005,-320006,-320007,-320008,-320009,-320010,-320011,-320012,-320013,-320014,-330005,-330006,-330007,-330008,-330009,-330010,-330011,-330012,-330013,-330014,-340005,-340006,-340007,-340008,-340009,-340010,-340011,-340012,-340013,-340014,-350005,-350006,-350007,-350008,-350009,-350010,-350011,-350012,-350013,-350014,-360005,-360006,-360007,-360008,-360009,-360010,-360011,-360012,-360013,-360014};
            }

            return new List<int>();
    }

        private static void Renderplayerup(Context ctx, int x, int y)
    {
        var alpha_red = _GetRedAsDecimal(255);
        var alpha_green = _GetGreenAsDecimal(255);
        var alpha_blue = _GetBlueAsDecimal(255);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(x * 53 * _XScaleFactor, y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();
        ctx.SetSourceRgb(black_red, black_green, black_blue);
        var rects = new List<int>(){1,16,32,2,16,33,3,15,35,4,15,35,5,15,36,6,14,36,7,14,36,8,14,37,9,14,37,10,14,37,11,14,36,12,14,36,13,14,36,14,14,36,15,14,35,16,15,35,17,15,35,18,15,18,18,28,34,19,14,18,19,28,34,20,13,33,21,12,14,21,17,17,21,19,29,21,32,36,22,11,13,22,17,17,22,19,29,22,32,37,23,11,13,23,17,17,23,19,31,23,35,38,24,10,12,24,18,31,24,36,38,25,10,12,25,17,31,25,37,38,26,10,11,26,17,31,26,37,39,27,10,11,27,16,32,27,37,39,28,10,11,28,16,32,28,38,39,29,10,11,29,16,33,29,38,39,30,10,11,30,14,33,30,36,39,31,9,11,31,14,33,31,36,39,32,9,11,32,17,33,32,36,38,33,11,11,33,17,33,33,37,38,34,11,11,34,15,33,34,37,38,35,12,38,36,13,37,37,16,34,38,16,33,39,16,17,39,20,33,40,16,17,40,28,33,41,16,17,41,32,33,42,16,17,42,23,27,42,32,33,43,16,17,43,22,28,43,32,33,44,16,18,44,21,23,44,26,28,44,32,33,45,14,23,45,27,28,45,32,33,46,13,23,46,27,33,47,13,23,47,27,33,48,13,23,48,27,34,49,14,23,49,27,34,50,15,23,50,27,34,51,17,22,51,27,34,52,29,34};
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    }

    private static void Renderplayerdown(Context ctx, int x, int y)
    {
        var alpha_red = _GetRedAsDecimal(255);
        var alpha_green = _GetGreenAsDecimal(255);
        var alpha_blue = _GetBlueAsDecimal(255);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(x * 53 * _XScaleFactor, y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();
        ctx.SetSourceRgb(black_red, black_green, black_blue);
        var rects = new List<int>(){1,18,29,2,15,31,3,14,33,4,13,34,5,13,34,6,12,34,7,12,35,8,12,21,8,28,35,9,11,18,9,30,35,10,11,17,10,31,36,11,11,17,11,19,20,11,27,28,11,32,36,12,11,16,12,19,20,12,27,28,12,32,36,13,11,16,13,19,20,13,24,24,13,27,28,13,32,36,14,11,16,14,24,24,14,32,36,15,12,15,15,32,36,16,12,15,16,32,36,17,12,15,17,20,27,17,32,36,18,12,15,18,20,27,18,32,36,19,13,16,19,32,35,20,13,18,20,29,35,21,11,19,21,27,35,22,10,13,22,17,31,22,33,36,23,10,12,23,16,32,23,34,36,24,10,11,24,16,32,24,35,37,25,10,11,25,16,26,25,29,32,25,35,37,26,10,11,26,16,26,26,29,32,26,36,37,27,10,11,27,16,26,27,29,32,27,36,37,28,10,12,28,15,37,29,10,12,29,15,37,30,11,31,30,36,37,31,11,31,31,36,37,32,11,32,32,35,37,33,10,12,33,16,36,34,10,13,34,15,35,35,11,32,36,12,32,37,13,32,38,14,16,38,23,24,38,31,32,39,14,16,39,23,24,39,31,32,40,14,15,40,23,24,40,31,32,41,14,15,41,22,25,41,31,32,42,14,15,42,22,25,42,31,33,43,14,16,43,21,23,43,25,26,43,32,33,44,14,16,44,21,23,44,25,26,44,32,33,45,14,18,45,21,22,45,25,27,45,31,34,46,13,22,46,25,27,46,29,34,47,13,22,47,26,27,47,29,34,48,13,22,48,26,34,49,13,22,49,26,34,50,14,22,50,28,34,51,17,22};
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    }

    private static void Renderplayerleft(Context ctx, int x, int y)
    {
        var alpha_red = _GetRedAsDecimal(255);
        var alpha_green = _GetGreenAsDecimal(255);
        var alpha_blue = _GetBlueAsDecimal(255);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(x * 53 * _XScaleFactor, y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();
        ctx.SetSourceRgb(black_red, black_green, black_blue);
        var rects = new List<int>(){0,20,30,1,18,33,2,16,35,3,15,35,4,15,36,5,14,37,6,13,18,6,21,37,7,13,18,7,24,37,8,12,17,8,27,37,9,11,18,9,22,23,9,28,37,10,11,18,10,22,23,10,30,37,11,10,17,11,22,23,11,31,37,12,9,16,12,19,20,12,31,37,13,9,16,13,19,20,13,32,37,14,9,17,14,32,37,15,8,17,15,32,37,16,8,17,16,19,25,16,31,37,17,8,25,17,31,37,18,8,19,18,30,37,19,8,20,19,29,36,20,8,24,20,28,36,21,8,13,21,19,35,22,8,12,22,19,35,23,8,11,23,18,34,24,9,10,24,18,34,25,17,34,26,17,33,27,17,32,28,16,31,29,15,17,29,19,31,30,15,17,30,19,31,31,14,16,31,18,31,32,14,16,32,18,25,32,28,31,33,14,25,33,28,30,34,15,30,35,18,30,36,17,18,36,29,30,37,17,18,37,29,31,38,17,18,38,29,31,39,17,18,39,30,32,40,16,18,40,23,25,40,30,32,41,14,18,41,22,25,41,31,33,42,13,18,42,21,26,42,31,33,43,12,26,43,32,34,44,11,22,44,25,27,44,31,34,45,11,21,45,26,27,45,29,34,46,11,20,46,26,34,47,11,20,47,26,34,48,11,20,48,26,34,49,12,19,49,26,33,50,14,17,50,26,33,51,26,32,52,27,31};
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    }

    private static void Renderplayerright(Context ctx, int x, int y)
    {
        var alpha_red = _GetRedAsDecimal(255);
        var alpha_green = _GetGreenAsDecimal(255);
        var alpha_blue = _GetBlueAsDecimal(255);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(x * 53 * _XScaleFactor, y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();
        ctx.SetSourceRgb(black_red, black_green, black_blue);
        var rects = new List<int>(){0,15,25,1,12,27,2,10,29,3,10,30,4,9,30,5,8,31,6,8,24,6,27,32,7,8,21,7,27,32,8,8,18,8,28,33,9,8,17,9,22,23,9,27,34,10,8,15,10,22,23,10,27,34,11,8,14,11,22,23,11,28,35,12,8,14,12,25,26,12,29,36,13,8,13,13,25,26,13,29,36,14,8,13,14,28,36,15,8,13,15,28,37,16,8,14,16,20,26,16,28,37,17,8,14,17,20,37,18,8,15,18,26,37,19,9,16,19,25,37,20,9,17,20,21,37,21,10,26,21,32,37,22,10,26,22,33,37,23,11,27,23,34,37,24,11,27,24,35,36,25,11,28,26,12,28,27,13,28,28,14,29,29,14,26,29,28,30,30,14,26,30,28,30,31,14,27,31,29,31,32,14,17,32,20,27,32,29,31,33,15,17,33,20,31,34,15,30,35,15,27,36,15,16,36,27,28,37,14,16,37,27,28,38,14,16,38,27,28,39,13,15,39,27,28,40,13,15,40,20,22,40,27,29,41,12,14,41,20,23,41,27,31,42,12,14,42,19,24,42,27,32,43,11,13,43,19,33,44,11,14,44,18,20,44,23,34,45,11,16,45,18,19,45,24,34,46,11,19,46,25,34,47,11,19,47,25,34,48,11,19,48,25,34,49,12,19,49,26,33,50,12,19,50,28,31,51,13,19,52,14,18};
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    }

    private static void Renderfollowerup(Context ctx, int x, int y)
    {
        var alpha_red = _GetRedAsDecimal(255);
        var alpha_green = _GetGreenAsDecimal(255);
        var alpha_blue = _GetBlueAsDecimal(255);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(x * 53 * _XScaleFactor, y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();
        ctx.SetSourceRgb(black_red, black_green, black_blue);
        var rects = new List<int>(){0,24,28,1,21,30,2,21,31,3,21,31,4,21,31,5,20,31,6,20,31,7,20,30,8,21,30,9,21,31,10,20,31,11,17,35,12,15,17,12,22,31,12,34,36,13,14,16,13,22,31,13,36,37,14,14,15,14,23,31,14,37,38,15,14,17,15,23,31,15,36,38,16,13,19,16,22,38,17,13,38,18,13,13,18,16,36,18,38,39,19,13,13,19,17,35,19,39,39,20,12,13,20,17,17,20,20,32,20,35,35,20,39,40,21,12,13,21,16,17,21,20,20,21,26,28,21,30,30,21,35,35,21,40,40,22,12,13,22,16,16,22,20,20,22,26,28,22,30,30,22,35,36,22,40,40,23,12,12,23,16,16,23,20,20,23,27,27,23,30,30,23,36,36,23,40,40,24,11,12,24,15,16,24,20,20,24,25,25,24,30,31,24,35,36,24,40,40,25,11,11,25,15,15,25,19,20,25,25,25,25,31,31,25,35,35,25,39,40,26,11,11,26,15,15,26,19,20,26,25,25,26,31,31,26,34,35,26,39,39,27,11,12,27,15,15,27,19,19,27,25,25,27,31,31,27,34,34,27,38,39,28,11,12,28,15,16,28,19,19,28,25,25,28,31,31,28,33,34,28,38,38,29,12,12,29,16,17,29,19,19,29,26,26,29,31,33,29,37,38,30,12,12,30,16,19,30,29,33,30,37,37,31,12,13,31,17,33,31,36,37,32,13,14,32,17,34,32,36,36,33,14,36,34,15,36,35,15,36,36,14,36,37,14,15,37,17,33,37,35,35,38,14,15,38,17,33,38,35,35,39,14,15,39,17,22,39,24,25,39,28,32,39,35,35,40,14,15,40,24,25,40,35,35,41,15,15,41,24,26,41,34,35,42,15,15,42,24,26,42,33,34,43,15,16,43,24,24,43,26,26,43,32,33,44,16,16,44,24,24,44,26,27,44,32,32,45,16,16,45,24,24,45,26,27,45,31,32,46,16,17,46,24,24,46,26,31,47,17,17,47,24,24,47,26,31,48,17,19,48,23,24,48,26,31,49,17,24,49,26,31,50,17,24,50,26,31,51,17,24,51,26,30,52,17,24,52,26,30};
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    }

    private static void Renderfollowerdown(Context ctx, int x, int y)
    {
        var alpha_red = _GetRedAsDecimal(255);
        var alpha_green = _GetGreenAsDecimal(255);
        var alpha_blue = _GetBlueAsDecimal(255);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(x * 53 * _XScaleFactor, y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();
        ctx.SetSourceRgb(black_red, black_green, black_blue);
        var rects = new List<int>(){0,22,28,1,20,30,2,19,30,3,19,30,4,19,21,4,26,30,5,18,20,5,27,31,6,18,20,6,22,22,6,26,26,6,28,31,7,18,20,7,22,22,7,26,26,7,28,31,8,18,20,8,23,23,8,28,31,9,18,20,9,26,26,9,28,31,10,18,20,10,23,25,10,28,31,11,19,21,11,27,30,12,19,23,12,26,30,13,19,21,13,24,25,13,28,30,14,15,22,14,28,34,15,14,15,15,18,23,15,27,35,16,14,14,16,18,23,16,27,31,16,35,37,17,13,14,17,18,22,17,28,31,17,37,38,18,12,15,18,17,23,18,25,25,18,27,32,18,35,38,19,12,38,20,11,39,21,11,11,21,13,37,21,39,39,22,10,11,22,15,15,22,17,24,22,26,31,22,35,35,22,39,40,23,10,10,23,14,15,23,18,23,23,27,30,23,35,36,23,40,40,24,10,10,24,14,14,24,21,21,24,29,29,24,36,36,24,40,40,25,10,10,25,14,14,25,21,21,25,29,29,25,36,36,25,40,40,26,10,10,26,14,14,26,21,21,26,29,29,26,36,36,26,40,40,27,10,11,27,14,15,27,21,21,27,29,29,27,35,36,27,39,40,28,11,11,28,15,16,28,21,21,28,25,25,28,29,29,28,35,35,28,39,39,29,11,12,29,16,16,29,20,20,29,30,30,29,34,35,29,39,39,30,12,13,30,16,17,30,19,21,30,29,31,30,34,34,30,38,39,31,13,13,31,17,22,31,28,34,31,37,38,32,13,14,32,17,23,32,27,32,32,37,37,33,14,31,33,36,37,34,16,33,34,35,36,35,16,35,36,16,16,36,18,30,36,33,33,37,16,16,37,19,29,37,33,33,38,16,16,38,19,28,38,33,33,39,16,16,39,21,27,39,33,33,40,16,16,40,24,25,40,32,33,41,16,17,41,24,26,41,32,33,42,16,17,42,24,24,42,26,26,42,32,32,43,17,17,43,24,24,43,26,27,43,32,32,44,17,17,44,24,24,44,26,32,45,17,18,45,24,24,45,26,32,46,17,18,46,24,24,46,26,32,47,17,20,47,24,24,47,26,32,48,17,24,48,26,32,49,18,24,49,26,31,50,18,24,50,26,31,51,18,24,51,27,31,52,18,24,52,27,31};
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    }

    private static void Renderfollowerleft(Context ctx, int x, int y)
    {
        var alpha_red = _GetRedAsDecimal(255);
        var alpha_green = _GetGreenAsDecimal(255);
        var alpha_blue = _GetBlueAsDecimal(255);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(x * 53 * _XScaleFactor, y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();
        ctx.SetSourceRgb(black_red, black_green, black_blue);
        var rects = new List<int>(){1,23,28,2,22,29,3,21,30,4,20,31,5,20,31,6,20,21,6,25,32,7,21,21,7,23,23,7,25,32,8,21,21,8,23,23,8,26,32,9,20,21,9,27,32,10,20,20,10,25,25,10,28,32,11,21,21,11,23,24,11,27,32,12,21,21,12,26,32,13,21,23,13,25,31,14,23,31,15,25,31,16,25,31,17,24,32,18,23,27,18,29,33,19,23,23,19,25,26,19,30,32,20,21,23,20,31,32,21,20,22,21,31,31,22,19,27,22,31,32,23,19,33,24,19,33,25,20,26,25,30,31,25,33,33,26,21,23,26,26,26,26,30,30,26,33,33,27,23,23,27,26,26,27,30,30,27,33,33,28,23,23,28,25,26,28,29,30,28,33,33,29,23,25,29,28,30,29,32,33,30,23,24,30,28,28,30,30,32,31,23,24,31,27,28,31,30,31,32,22,23,32,26,27,32,30,31,33,21,22,33,26,26,33,30,32,34,20,21,34,25,26,34,29,32,35,20,20,35,24,25,35,28,33,36,20,20,36,23,34,37,20,35,38,21,35,39,20,21,39,24,35,40,19,20,40,29,35,41,19,19,41,32,34,42,18,19,42,26,26,42,31,33,43,18,18,43,27,30,43,32,33,44,17,18,44,28,29,44,32,33,45,17,18,45,27,28,45,33,34,46,17,17,46,26,27,46,33,34,47,16,17,47,25,26,47,34,34,48,16,19,48,24,25,48,27,27,48,34,34,49,16,25,49,27,28,49,33,35,50,16,24,50,28,35,51,17,24,51,28,35,52,17,24,52,29,35};
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    }

    private static void Renderfollowerright(Context ctx, int x, int y)
    {
        var alpha_red = _GetRedAsDecimal(255);
        var alpha_green = _GetGreenAsDecimal(255);
        var alpha_blue = _GetBlueAsDecimal(255);

        var black_red = _GetRedAsDecimal(0);
        var black_green = _GetGreenAsDecimal(0);
        var black_blue = _GetBlueAsDecimal(0);

        ctx.SetSourceRgb(alpha_red, alpha_green, alpha_blue);
        ctx.NewPath();
        ctx.Rectangle(x * 53 * _XScaleFactor, y * 53 * _YScaleFactor, 53 *  _XScaleFactor, 53 * _YScaleFactor);
        ctx.Fill();
        ctx.SetSourceRgb(black_red, black_green, black_blue);
        var rects = new List<int>(){1,24,29,2,23,30,3,22,31,4,21,32,5,21,32,6,20,27,6,31,32,7,20,27,7,29,29,7,31,31,8,20,26,8,29,29,8,31,31,9,20,25,9,31,32,10,20,24,10,27,27,10,32,32,11,20,25,11,28,29,11,31,31,12,20,26,12,31,31,13,21,27,13,29,31,14,21,29,15,21,27,16,21,27,17,20,28,18,19,23,18,25,29,19,20,22,19,26,27,19,29,29,20,20,21,20,29,31,21,21,21,21,30,32,22,20,21,22,25,33,23,19,33,24,19,33,25,19,19,25,21,22,25,26,32,26,19,19,26,22,22,26,26,26,26,29,31,27,19,19,27,22,22,27,26,26,27,29,29,28,19,19,28,22,23,28,26,27,28,29,29,29,19,20,29,22,24,29,27,29,30,20,22,30,24,24,30,28,29,31,21,22,31,24,25,31,28,29,32,21,22,32,25,26,32,29,30,33,20,22,33,26,26,33,30,31,34,20,23,34,26,27,34,31,32,35,19,24,35,27,28,35,32,32,36,18,29,36,32,32,37,17,32,38,17,31,39,17,28,39,31,32,40,17,23,40,32,33,41,18,20,41,33,33,42,19,21,42,26,26,42,33,34,43,19,20,43,22,25,43,34,34,44,19,20,44,23,24,44,34,35,45,18,19,45,24,25,45,34,35,46,18,19,46,25,26,46,35,35,47,18,18,47,26,27,47,35,36,48,18,18,48,25,25,48,27,28,48,33,36,49,17,19,49,24,25,49,27,36,50,17,24,50,28,36,51,17,24,51,28,35,52,17,23,52,28,35};
        for(int i = 0; i <= rects.Count - 3; i += 3) 
        {
            var y_start = (y * 53 + rects[i]) * _YScaleFactor;
            var y_end = y_start + _YScaleFactor;
            var x_start = (x * 53 + rects[i + 1]) * _XScaleFactor;
            var x_end = (x * 53 + rects[i + 2]) * _XScaleFactor;
            ctx.NewPath();
            ctx.Rectangle(x_start, y_start, (x_end - x_start + _XScaleFactor), (y_end - y_start + 1));
            ctx.Fill();
        }
    }

    
}
