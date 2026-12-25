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
                    ret.AppendLine("    ZZZ_CURRENT_PLAYER_X := " + warp.after_player_x.ToString() + ";");
                    ret.AppendLine("    ZZZ_CURRENT_PLAYER_Y := " + warp.after_player_y.ToString() + ";");
                    ret.AppendLine("    ZZZ_CURRENT_SCREEN_X := " + warp.after_screen_x.ToString() + ";");
                    ret.AppendLine("    ZZZ_CURRENT_SCREEN_Y := " + warp.after_screen_y.ToString() + ";");
                    ret.AppendLine("    RETURN " + warp.scene_number + ";");
                    ret.AppendLine("  END;");
                    ret.AppendLine();
                    ret.AppendLine("");
                });
            });
            ret.AppendLine("  RETURN -1;");
            return ret.ToString();
        }
    }
}
