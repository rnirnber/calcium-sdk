using CalciumSDK.Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

namespace CalciumSDK.Scenes
{
    public static class GetAltActivations
    {
        public static string Get()
        {
            var ret1 = new StringBuilder();
            ret1.AppendLine("EXPORT ZZZ_SHOULD_ENABLE_ALT(x, y, s)");
            ret1.AppendLine("BEGIN");
            var ret2 = new StringBuilder();
            ret2.AppendLine("EXPORT ZZZ_SHOULD_DISABLE_ALT(x, y, s)");
            ret2.AppendLine("BEGIN");

            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
                Path.DirectorySeparatorChar + "scenes";

            Directory.GetFiles(scenesPath).ToList().ForEach((f) =>
            {
                if (f.IndexOf(".json") > -1)
                {
                    var deserialized = JsonSerializer.Deserialize<SceneBlueprint>(
                        MagicFileEncoding.FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                    var this_scene_num = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace("scene_", "").Replace(".json", "");
                    while (this_scene_num[0] == '0')
                    {
                        this_scene_num = this_scene_num.Substring(1);
                    }
                    deserialized.alternative_player_activation_points.ForEach((ap) =>
                    {
                        ret1.AppendLine("  IF s == " + this_scene_num + " AND x == " + ap["x"] + " AND y == " + ap["y"] + " THEN");
                        ret1.AppendLine("    RETURN TRUE;");
                        ret1.AppendLine("  END;");
                    });
                    deserialized.alternative_player_deactivation_points.ForEach((ap) =>
                    {
                        ret2.AppendLine("  IF s == " + this_scene_num + " AND x == " + ap["x"] + " AND y == " + ap["y"] + " THEN");
                        ret2.AppendLine("    RETURN TRUE;");
                        ret2.AppendLine("  END;");
                    });
                }
            });
            ret1.AppendLine("  RETURN FALSE;");
            ret1.AppendLine("END;");
            ret2.AppendLine("  RETURN FALSE;");
            ret2.AppendLine("END;");
            return ret1.ToString() + "\n" + ret2.ToString();
        }
    }
}
