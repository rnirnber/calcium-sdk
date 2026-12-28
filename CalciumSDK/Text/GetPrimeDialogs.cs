using CalciumSDK.Models;
using MagicFileEncoding;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace CalciumSDK.Text
{
    internal class GetPrimeDialogs
    {
        public static string Get()
        {
            var ret = new StringBuilder();
            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
            Path.DirectorySeparatorChar + "scenes";
            ret.AppendLine("  LOCAL ret := [-2];");

            Directory.GetFiles(scenesPath).ToList().ForEach((f) =>
            {
                if(f.IndexOf(".json") > -1)
                {
                    var this_scene = JsonSerializer.Deserialize<SceneBlueprint>(
                    FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                    var dir_code_mapping = new Dictionary<string, int>()
                    {
                        {"up", 1},
                        {"down", 2 },
                        {"left", 3 },
                        {"right", 4 }
                    };
                    var sname = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace(".json", "").Replace("scene_", "");
                    while (sname[0] == '0')
                    {
                        sname = sname.Substring(1);
                    }

                    this_scene.dialogs.ForEach((d) =>
                    {
                        var trimmed = d.txt.Trim();

                        while (trimmed.IndexOf("\n\n") > -1)
                        {
                            trimmed = trimmed.Replace("\n\n", "\n");
                        }

                        var conditions = "TRUE";
                        d.eligibility_statements["prime"].ForEach((s) =>
                        {
                            conditions += " AND ";
                            conditions += s;
                        });
                        ret.AppendLine("  IF (s == " + sname.ToString() + " AND x == " + d.x.ToString() + " AND y == " + d.y.ToString() + " AND ZZZ_CURRENT_PLAYER_DIR == " + dir_code_mapping[d.required_dir] + ") AND (" + conditions + ") THEN");
                        ret.Append("    ret := [");

                        var lines = trimmed.Split("\n").ToList();
                        var curr_t = 0;
                        var ltally = lines.Count;
                        lines.ForEach((line) =>
                        {
                            var this_idx = 0;
                            var chars = line.ToCharArray().ToList();
                            var tally = chars.Count();
                            chars.ForEach((c) =>
                            {
                                ret.Append(((int)c).ToString());
                                if (this_idx != tally - 1)
                                {
                                    ret.Append(",");
                                }

                                this_idx++;
                            });
                            if (curr_t != ltally - 1)
                            {
                                ret.Append(",-1,");
                            }
                            curr_t++;

                        });
                        ret.AppendLine("];");
                        ret.AppendLine("  END;");
                        if (d.eligibility_failure_msg.Trim().Length > 0)
                        {
                            var trimmed2 = d.txt.Trim();

                            while (trimmed2.IndexOf("\n\n") > -1)
                            {
                                trimmed2 = trimmed2.Replace("\n\n", "\n");
                            }
                            var conditions2 = "TRUE";
                            d.eligibility_statements["prime"].ForEach((s) =>
                            {
                                conditions2 += " AND ";
                                conditions2 += s;
                            });
                            ret.AppendLine("  IF (s == " + sname.ToString() + " AND x == " + d.x.ToString() + " AND y == " + d.y.ToString() + " AND ZZZ_CURRENT_PLAYER_DIR == " + dir_code_mapping[d.required_dir] + ") AND ((" + conditions2 + ") <> TRUE) THEN");
                            ret.AppendLine("    ret := [-3];");
                            ret.AppendLine("  END;");
                        }
                    });
                }
            });
            ret.AppendLine("  RETURN ret;");
            return ret.ToString();
        }
        public static string GetAlt()
        {
            var ret = new StringBuilder();
            ret.AppendLine("  LOCAL ret := [-2];");
            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
            Path.DirectorySeparatorChar + "scenes";

            Directory.GetFiles(scenesPath).ToList().ForEach((f) =>
            {
                if (f.IndexOf(".json") > -1)
                {
                    var this_scene = JsonSerializer.Deserialize<SceneBlueprint>(
                    FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                    var sname = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace(".json", "").Replace("scene_", "");
                    while (sname[0] == '0')
                    {
                        sname = sname.Substring(1);
                    }

                    this_scene.dialogs.ForEach((d) =>
                    {
                        var trimmed2 = d.eligibility_failure_msg.Trim();
                        while (trimmed2.IndexOf("\n\n") > -1)
                        {
                            trimmed2 = trimmed2.Replace("\n\n", "\n");
                        }
                        if (trimmed2.Length > 0)
                        {

                            ret.AppendLine("  IF s == " + sname.ToString() + " AND x == " + d.x.ToString() + " AND y == " + d.y.ToString() + " THEN");
                            ret.Append("    ret := [");

                            var lines = trimmed2.Split("\n").ToList();
                            var curr_t = 0;
                            var ltally = lines.Count;
                            lines.ForEach((line) =>
                            {
                                var this_idx = 0;
                                var chars = line.ToCharArray().ToList();
                                var tally = chars.Count();
                                chars.ForEach((c) =>
                                {
                                    ret.Append(((int)c).ToString());
                                    if (this_idx != tally - 1)
                                    {
                                        ret.Append(",");
                                    }

                                    this_idx++;
                                });
                                if (curr_t != ltally - 1)
                                {
                                    ret.Append(",-1,");
                                }
                                curr_t++;

                            });
                            ret.AppendLine("];");
                            ret.AppendLine("  END;");
                        }

                        
                    });
                }
            });
            ret.AppendLine("  RETURN ret;");
            return ret.ToString();
        }
        public static string GetCallbacks()
        {
            var ret = new StringBuilder();

            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
            Path.DirectorySeparatorChar + "scenes";

            Directory.GetFiles(scenesPath).ToList().ForEach((f) =>
            {
                if (f.IndexOf(".json") > -1)
                {

                    var this_scene_num = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace("scene_", "").Replace(".json", "");
                    while (this_scene_num[0] == '0')
                    {
                        this_scene_num = this_scene_num.Substring(1);
                    }
                    var this_scene = JsonSerializer.Deserialize<SceneBlueprint>(
                    FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                    this_scene.dialogs.ForEach((d) =>
                    {
                        ret.AppendLine("  IF x == " + d.x.ToString() + " AND y == " + d.y.ToString() + " AND s == " + this_scene_num + " THEN ");
                        d.on_finished_callback_statements["prime"].ForEach((ofs) =>
                        {
                            ret.AppendLine("    " + ofs + ";");
                        });
                        ret.AppendLine("  END;");
                    });
                }
            });
            return ret.ToString();
        }
        public static string GetFailureCallbacks()
        {
            var ret = new StringBuilder();
            string scenesPath = Helpers.GET_ROOT_SDK_PATH() + Path.DirectorySeparatorChar + Program.SELECTED_PROJECT +
            Path.DirectorySeparatorChar + "scenes";

            Directory.GetFiles(scenesPath).ToList().ForEach((f) =>
            {
                if (f.IndexOf(".json") > -1)
                {

                    var this_scene_num = f.Split(Path.DirectorySeparatorChar).ToList().Last().Replace("scene_", "").Replace(".json", "");
                    while (this_scene_num[0] == '0')
                    {
                        this_scene_num = this_scene_num.Substring(1);
                    }
                    var this_scene = JsonSerializer.Deserialize<SceneBlueprint>(
                    FileEncoding.ReadAllText(f), AppJsonContext.Default.SceneBlueprint);

                    this_scene.dialogs.ForEach((d) =>
                    {
                        ret.AppendLine("  IF x == " + d.x.ToString() + " AND y == " + d.y.ToString() + " AND s == " + this_scene_num + " THEN ");
                        d.on_eligibility_failed_statements["prime"].ForEach((ofs) =>
                        {
                            ret.AppendLine("    " + ofs + ";");
                        });
                        ret.AppendLine("  END;");
                    });
                }
            });
            return ret.ToString();
        }

    }
}
