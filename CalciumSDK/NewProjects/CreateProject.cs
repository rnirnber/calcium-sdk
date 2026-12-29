using System;
using System.Collections.Generic;
using System.Text;
using System.Reflection;
using System.Security.Cryptography;

namespace CalciumSDK
{
    public static partial class Program
    {
        public static bool TryCreateProject(string projectName)
        {
            Console.Clear();
            var ret = false;
            try
            {
                Console.WriteLine($"Creating project: {projectName}");
                if (!Directory.Exists(Helpers.GetDocsFolder() + Path.DirectorySeparatorChar + "CalciumProjects"))
                {
                    Directory.CreateDirectory(Helpers.GetDocsFolder() + Path.DirectorySeparatorChar + "CalciumProjects");
                }
                if (Directory.Exists(Helpers.GetDocsFolder() + Path.DirectorySeparatorChar + "CalciumProjects" + Path.DirectorySeparatorChar + projectName))
                {
                    Console.Clear();
                    Console.WriteLine($"Project {projectName} already exists. Please choose a different name.");
                    Console.Out.Flush();
                    Thread.Sleep(2000);
                    return false;
                }
                var new_path = Helpers.GetDocsFolder() + Path.DirectorySeparatorChar + "CalciumProjects" + Path.DirectorySeparatorChar + projectName;

                Directory.CreateDirectory(new_path);
                Directory.CreateDirectory(new_path + Path.DirectorySeparatorChar + "assets");
                Directory.CreateDirectory(new_path + Path.DirectorySeparatorChar + "scenes");

                var assembly = Assembly.GetExecutingAssembly();
                var assets_to_copy = new Dictionary<string, string>()
                {
                    {"outdoors_0012.bmp", "asset_0001.bmp" },
                    {"outdoors_0009.bmp", "asset_0002.bmp" },
                    {"asset_black.bmp", "asset_0003.bmp" },
                    {"cactus.bmp", "asset_0004.bmp"},
                    {"asset_white.bmp", "asset_0005.bmp" }
                };

                assets_to_copy.Keys.ToList().ForEach((key) =>
                {
                    using (Stream stream = assembly.GetManifestResourceStream("CalciumSDK.v2_assets." + key))
                    {
                        if (stream != null)
                        {
                            using (MemoryStream ms = new MemoryStream())
                            {
                                stream.CopyTo(ms);
                                byte[] resourceBytes = ms.ToArray();

                                File.WriteAllBytes(new_path + Path.DirectorySeparatorChar + "assets" + Path.DirectorySeparatorChar + assets_to_copy[key], resourceBytes);

                                using (SHA512 sha512 = SHA512.Create())
                                {
                                    byte[] sig_bytes = sha512.ComputeHash(resourceBytes.ToArray());
                                    string hash_str = BitConverter.ToString(sig_bytes).Replace("-", "").ToLowerInvariant();
                                    File.WriteAllText(new_path + Path.DirectorySeparatorChar + "assets" + Path.DirectorySeparatorChar + assets_to_copy[key].Replace(".bmp", ".signature"), hash_str);
                                }
                            }
                        }
                    }
                });                

                var scenes_to_copy = new Dictionary<string, string>()
                {
                    {"scene1.bmp", "scene_0001.bmp"}
                };

                scenes_to_copy.Keys.ToList().ForEach((key) =>
                {
                    using (Stream stream = assembly.GetManifestResourceStream("CalciumSDK.v2_assets." + key))
                    {
                        if (stream != null)
                        {
                            using (MemoryStream ms = new MemoryStream())
                            {
                                stream.CopyTo(ms);
                                byte[] resourceBytes = ms.ToArray();

                                File.WriteAllBytes(new_path + Path.DirectorySeparatorChar + "scenes" + Path.DirectorySeparatorChar + scenes_to_copy[key], resourceBytes);

                                using (SHA512 sha512 = SHA512.Create())
                                {
                                    byte[] sig_bytes = sha512.ComputeHash(resourceBytes.ToArray());
                                    string hash_str = BitConverter.ToString(sig_bytes).Replace("-", "").ToLowerInvariant();
                                    File.WriteAllText(new_path + Path.DirectorySeparatorChar + "scenes" + Path.DirectorySeparatorChar + scenes_to_copy[key].Replace(".bmp", ".signature"), hash_str);
                                }
                            }
                        }
                    }
                });  
                
                using (Stream stream = assembly.GetManifestResourceStream("CalciumSDK.v2_assets.main_menu.bmp"))
                {
                    if (stream != null)
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            stream.CopyTo(ms);
                            byte[] resourceBytes = ms.ToArray();

                            File.WriteAllBytes(new_path + Path.DirectorySeparatorChar + "main_menu.bmp", resourceBytes);
                        }
                    }
                }

                Directory.CreateDirectory(new_path + Path.DirectorySeparatorChar + "dist");
                Directory.CreateDirectory(new_path + Path.DirectorySeparatorChar + "dist" + Path.DirectorySeparatorChar + "ubuntu");
                Directory.CreateDirectory(new_path + Path.DirectorySeparatorChar + "dist" + Path.DirectorySeparatorChar + "prime");
                Directory.CreateDirectory(new_path + Path.DirectorySeparatorChar + "internals" + Path.DirectorySeparatorChar + "prime");
                Directory.CreateDirectory(new_path + Path.DirectorySeparatorChar + "internals" +
                                          Path.DirectorySeparatorChar + "ubuntu");
                using (Stream stream = assembly.GetManifestResourceStream("CalciumSDK.v2_assets.assets.ppl"))
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        stream.CopyTo(ms);
                        byte[] resourceBytes = ms.ToArray();

                        File.WriteAllBytes(new_path + Path.DirectorySeparatorChar + "assets.ppl_DO_NOT_EDIT", resourceBytes);
                    }
                }
                using (Stream stream = assembly.GetManifestResourceStream("CalciumSDK.v2_assets.config.json"))
                {
                    if (stream != null)
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            stream.CopyTo(ms);
                            byte[] resourceBytes = ms.ToArray();

                            File.WriteAllBytes(new_path + Path.DirectorySeparatorChar + "main_menu.bmp", resourceBytes);
                        }
                    }
                }
                Directory.CreateDirectory(new_path + Path.DirectorySeparatorChar + "player");
                new List<string>() { "up", "down", "left", "right" }.ForEach((s) =>
                {
                    using (Stream stream = assembly.GetManifestResourceStream("CalciumSDK.v2_assets.player_" + s + ".bmp"))
                    {
                        if (stream != null)
                        {
                            using (MemoryStream ms = new MemoryStream())
                            {
                                stream.CopyTo(ms);
                                byte[] resourceBytes = ms.ToArray();

                                File.WriteAllBytes(new_path + Path.DirectorySeparatorChar + "player"  + Path.DirectorySeparatorChar + "player_" + s + ".bmp", resourceBytes);
                            }
                        }
                    }
                    using (Stream stream = assembly.GetManifestResourceStream("CalciumSDK.v2_assets.follower_" + s + ".bmp"))
                    {
                        if (stream != null)
                        {
                            using (MemoryStream ms = new MemoryStream())
                            {
                                stream.CopyTo(ms);
                                byte[] resourceBytes = ms.ToArray();

                                File.WriteAllBytes(new_path + Path.DirectorySeparatorChar + "player"  + Path.DirectorySeparatorChar + "follower_" + s + ".bmp", resourceBytes);
                            }
                        }
                    }
                    using (Stream stream = assembly.GetManifestResourceStream("CalciumSDK.v2_assets.alt_" + s + ".bmp"))
                    {
                        if (stream != null)
                        {
                            using (MemoryStream ms = new MemoryStream())
                            {
                                stream.CopyTo(ms);
                                byte[] resourceBytes = ms.ToArray();

                                File.WriteAllBytes(new_path + Path.DirectorySeparatorChar + "player" + Path.DirectorySeparatorChar + "alt_" + s + ".bmp", resourceBytes);
                            }
                        }
                    }
                });
                Console.WriteLine("Project created successfully!");
                Console.Out.Flush();
                Thread.Sleep(1000);
                return true;
            }
            catch(Exception ex)
            {
                Console.WriteLine("There was an error in creating the project.");
                Console.Out.Flush();
                Thread.Sleep(1000 * 3);
                return false;
            }
            
        }
    }
}
