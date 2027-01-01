using CalciumSDK.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using static System.Net.WebRequestMethods;

namespace CalciumSDK.Warps
{
    public class BuildPrime
    {
        public static string Build()
        {
            var ret = new StringBuilder();
            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
                            Path.DirectorySeparatorChar + "scenes";

            var files = Directory.GetFiles(scenesPath).ToList().Where((s) => s.EndsWith(".json")).ToList();
            files.ForEach((f) =>
            {
                var this_scene_num = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace("scene_", "").Replace(".bmp", "");
                while (this_scene_num[0] == '0')
                {
                    this_scene_num = this_scene_num.Substring(1);
                }
                var deserialized = JsonSerializer.Deserialize<SceneBlueprint>(
                            MagicFileEncoding.FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                deserialized.warps.ForEach((warp) =>
                {
                    ret.Append("  ");
                    ret.Append("IF s == " + this_scene_num.ToString().Replace(".json", "") + " AND x == " + warp.x + " AND y == " + warp.y + " AND (");
                    var cond_tally = warp.allowed_conditions["prime"].Count;
                    if(cond_tally == 0)
                    {
                        ret.AppendLine("TRUE) THEN");
                    }
                    else
                    {
                        var cond_curr = 0;
                        warp.allowed_conditions["prime"].ForEach((c) =>
                        {
                            ret.Append(c);
                            if (cond_curr < cond_tally - 1)
                            {
                                ret.Append(" AND ");
                            }
                            cond_curr++;                            

                        });
                        ret.AppendLine(" AND TRUE) THEN");
                    }

                    var wkeys = new Dictionary<string, int>()
                    {
                        {"up",1 },
                        {"down",2 },
                        {"left",3 },
                        {"right",4 }
                    };

                    ret.AppendLine("    ZZZ_CURRENT_PLAYER_X := " + warp.after_player_x.ToString() + ";");
                    ret.AppendLine("    ZZZ_CURRENT_PLAYER_Y := " + warp.after_player_y.ToString() + ";");
                    ret.AppendLine("    ZZZ_CURRENT_SCREEN_X := " + warp.after_screen_x.ToString() + ";");
                    ret.AppendLine("    ZZZ_CURRENT_SCREEN_Y := " + warp.after_screen_y.ToString() + ";");
                    ret.AppendLine("    ZZZ_CURRENT_PLAYER_DIR := " + wkeys[warp.after_player_dir].ToString() + ";");
                    ret.AppendLine("    RETURN " + warp.scene_number + ";");
                    ret.AppendLine("  END;");
                    ret.AppendLine();
                    ret.AppendLine("");

                    ret.Append("  IF s == " + this_scene_num.ToString().Replace(".json", "") + " AND x == " + warp.x + " AND y == " + warp.y + " AND (");
                   
                    var cond_tally2 = warp.allowed_conditions["prime"].Count;
                    if (cond_tally2 == 0)
                    {
                        ret.AppendLine("TRUE) THEN");
                    }
                    else
                    {
                        var cond_curr = 0;
                        warp.allowed_conditions["prime"].ForEach((c) =>
                        {
                            ret.Append(c);
                            if (cond_curr < cond_tally2 - 1)
                            {
                                ret.Append(" AND ");
                            }
                            cond_curr++;

                        });
                        ret.AppendLine(" AND TRUE) <> TRUE THEN");
                    }
                    ret.AppendLine("    ZZZ_CURRENT_DIALOG_IDX := 1;");
                    ret.AppendLine("    ZZZ_CURRENT_MODE := 6;");
                    ret.AppendLine("    ZZZ_WARP_FAIL_CB(ZZZ_CURRENT_PLAYER_X, ZZZ_CURRENT_PLAYER_Y, ZZZ_CURRENT_SCENE_NUM);");
                    ret.AppendLine("    LOCAL x := ZZZ_GET_WARP_FAILURE_DIALOG(ZZZ_CURRENT_PLAYER_X, ZZZ_CURRENT_PLAYER_Y, ZZZ_CURRENT_SCENE_NUM);");
                    ret.AppendLine("    ZZZ_CURRENT_DIALOG_ARR := x;");
                    ret.AppendLine("    LOCAL y := ZZZ_GET_TEXT_PAGE(x, 1);");
                    ret.AppendLine("    ZZZ_RENDER_TEXT_PAGE(y);");
                    ret.AppendLine("    ZZZ_ADJUST__AFTER_WARP_FAIL();");
                    ret.AppendLine("    FREEZE();");
                    ret.AppendLine("  END;");
                });
            });


            ret.AppendLine("  RETURN -1;");
            return ret.ToString();
        }
        public static string GetWarpFailureDialog()
        {
            var ret = new StringBuilder();

            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
                            Path.DirectorySeparatorChar + "scenes";

            var files = Directory.GetFiles(scenesPath).ToList().Where((s) => s.EndsWith(".json")).ToList();
            files.ForEach((f) =>
            {
                var this_scene_num = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace("scene_", "").Replace(".bmp", "");
                while (this_scene_num[0] == '0')
                {
                    this_scene_num = this_scene_num.Substring(1);
                }
                var deserialized = JsonSerializer.Deserialize<SceneBlueprint>(
                            MagicFileEncoding.FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                deserialized.warps.ForEach((warp) =>
                {
                    if (warp.on_condition_failed_msg == null || warp.on_condition_failed_msg.Trim().Length == 0)
                    {
                        return;
                    }
                    ret.Append("  ");
                    ret.Append("IF (s == " + this_scene_num.ToString().Replace(".json", "") + " AND x == " + warp.x + " AND y == " + warp.y + ") AND (");
                    var cond_tally = warp.allowed_conditions["prime"].Count;
                    
                    var cond_curr = 0;
                    warp.allowed_conditions["prime"].ForEach((c) =>
                    {
                        ret.Append(c);
                        if (cond_curr < cond_tally - 1)
                        {
                            ret.Append(" AND ");
                        }
                        cond_curr++;
                    });
                    ret.AppendLine(" AND TRUE) <> TRUE THEN");
                    var trimmed2 = warp.on_condition_failed_msg.Trim().Replace("\r", "");
                    while (trimmed2.IndexOf("\n\n") > -1)
                    {
                        trimmed2 = trimmed2.Replace("\n\n", "\n");
                    }
                    var lines2 = trimmed2.Split("\n").ToList();
                    ret.Append("    RETURN [");

                    lines2.ForEach((line) =>
                    {

                        var this_idx = 0;
                        var chars = line.ToCharArray().ToList();
                        var tally = chars.Count();
                        chars.ForEach((c) =>
                        {
                            ret.Append((((int)c).ToString()));
                            if (this_idx != tally - 1)
                            {
                                ret.Append(",");
                            }

                            this_idx++;
                        });
                        if (line.GetHashCode() != lines2.Last().GetHashCode())
                        {
                            ret.Append(",-1,");
                        }
                    });
                    ret.AppendLine("];");
                    ret.AppendLine();
                    ret.AppendLine("  END;");
                    ret.AppendLine("  RETURN [-2];");
                    ret.AppendLine();
                    ret.AppendLine("");
                });
            });
            return ret.ToString();
        }
        public static string GetWarpFailureCallbackCode()
        {
            var ret = new StringBuilder();

            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
                            Path.DirectorySeparatorChar + "scenes";

            var files = Directory.GetFiles(scenesPath).ToList().Where((s) => s.EndsWith(".json")).ToList();
            files.ForEach((f) =>
            {
                var this_scene_num = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace("scene_", "").Replace(".bmp", "");
                while (this_scene_num[0] == '0')
                {
                    this_scene_num = this_scene_num.Substring(1);
                }
                var deserialized = JsonSerializer.Deserialize<SceneBlueprint>(
                            MagicFileEncoding.FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                deserialized.warps.ForEach((warp) =>
                {
                    ret.AppendLine("  IF s == " + this_scene_num.Replace(".json", "").Replace(".bmp", "") + " AND x == " + warp.x.ToString() + " AND y == " + warp.y.ToString() + " THEN");
                    warp.on_failed_statements["prime"].ForEach((statement) =>
                    {
                        ret.AppendLine("    " + statement + ";");
                    });
                    ret.AppendLine("  END;");
                });
            });
            return ret.ToString();
        }
        public static string GetWarpFinishedCallbacks()
        {
            var ret = new StringBuilder();

            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
                            Path.DirectorySeparatorChar + "scenes";

            var files = Directory.GetFiles(scenesPath).ToList().Where((s) => s.EndsWith(".json")).ToList();
            files.ForEach((f) =>
            {
                var this_scene_num = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace("scene_", "").Replace(".bmp", "");
                while (this_scene_num[0] == '0')
                {
                    this_scene_num = this_scene_num.Substring(1);
                }
                var deserialized = JsonSerializer.Deserialize<SceneBlueprint>(
                            MagicFileEncoding.FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                deserialized.warps.ForEach((warp) =>
                {
                    ret.AppendLine("  IF s == " + this_scene_num.Replace(".json", "").Replace(".bmp", "") + " AND x == " + warp.x.ToString() + " AND y == " + warp.y.ToString() + " THEN");
                    warp.on_finished_statements["prime"].ForEach((statement) =>
                    {
                        ret.AppendLine("    " + statement + ";");
                    });
                    ret.AppendLine("  END;");
                });
            });
            return ret.ToString();
        }
    }
}
