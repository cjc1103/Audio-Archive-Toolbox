using IniParser;
using IniParser.Model;
using Windows.Media.Capture;

namespace nsAATB
{
    public partial class clMain
    {
        static IniData ReadConfiguration(string ConfigurationFileName,
                                         string RootDir)
        {
            /* Reads configuration file and returns data structure with configuration data
             * Inputs
             *   ConfigurationFileName   name of the configuration file (including extension)
             *   RootDir                 root directory where the configuration file is located
             * Output
             *   ConfigData              data structure containing the configuration data read from the file
             *                           if file is not found or empty, then null is returned
             */
            var FileIniData = new FileIniDataParser();
            string ConfigurationFilePath;
            IniData ConfigData = null;

            // build filepaths
            ConfigurationFilePath = RootDir + ConfigurationFileName;
            // set configuration options
            FileIniData.Parser.Configuration.SkipInvalidLines = true;
            // default comment string
            FileIniData.Parser.Configuration.CommentString = "#";

            // read configuration file
            try
            {
                ConfigData = FileIniData.ReadFile(ConfigurationFilePath);
                Log.WriteLine("Using configuration file: " + ConfigurationFilePath);
            }
            catch (Exception)
            {
                Log.WriteLine("Using default configuration");
            }

            return ConfigData;
        } // end ReadConfiguration

        static void GetIniData(IniData ConfigData)
        {
            /* Get data from configuration file
             * Input:
             *   ConfigData data structure previously created with ini file data
             * Outputs:
             *   INFOTXT and CUESHEET file extensions (global)
             *   Default values of the infotext and cuesheet variables are set in the Program method
             *   FilesToDelete and DirsToDelete are global lists defined in Program method
             */

            // [Settings]
            // InfoTextFileExtension = <.extension>
            INFOTXT = GetKeyValueFromConfigData(ConfigData, INFOTXTdefault, "Settings", "InfotextFileExtension");
            ALLINFOTXT = "*." + INFOTXT;
            if (Debug) Console.WriteLine("dbg: infotext file extension: {0}", INFOTXT);

            // [Settings]
            // CuesheetFileExtension = <.extension>
            INFOCUE = GetKeyValueFromConfigData(ConfigData, INFOCUEdefault, "Settings", "CuesheetFileExtension");
            ALLINFOCUE = "*." + INFOCUE;
            if (Debug) Console.WriteLine("dbg: cuesheet extension: {0}", INFOCUE);

            // [FilesToDelete]
            // xx = <.extension>
            FilesToDelete = GetListFromConfigData(ConfigData, "FilesToDelete");
            if (Debug) Console.WriteLine("dbg: files to delete: {0}", string.Join(", ", FilesToDelete));

            // [DirsToDelete]
            // xx = <directory>
            DirsToDelete = GetListFromConfigData(ConfigData, "DirsToDelete");
            if (Debug) Console.WriteLine("dbg: dirs to delete: {0}", string.Join(", ", DirsToDelete));

        } // end GetInidata
                
        static string[][] GetMacrosFromConfigData(IniData ConfigData)
        {
            /* Retrieve macros from configuration file
             * Inputs:
             *   ConfigData  data structure previously created with configuration file data
             * Outputs:
             *   Macros      two dimension string array of macros defined in configuration ini file
             */
            List<List<string>> MacroList = new List<List<string>>();
            if (ConfigData != null)
            {
                // Get the SectionData from the section "Macros"
                KeyDataCollection MacroKeys = ConfigData["Macros"];

                // build list from all key values in this section
                foreach (KeyData k in MacroKeys)
                {
                    List<string> MacroPair = new List<string> {k.KeyName, k.Value};
                    MacroList.Add(MacroPair);
                }
            }
            // convert list to two dimensional string array
            string[][] Macros = MacroList.Select(x => x.ToArray()).ToArray();

            return Macros;
        } //end GetMacrosFromConfigData

        static string[] ExpandCommandLineMacros(string[][] Macros, string[] InputCommandLineList)
        {
            /* expands the input command line to include macros defined in the configuration file
             *
             * Inputs
             *   ConfigData          parsed data from configuration ini file
             *   InputCommandLine    command line input as a list
             * Output
             *   ExpandedCommandLineList  command line list after macro substitution
             */

            string arg, opt;
            string ExpandedCommandLine = null;
            string[] ExpandedCommandLineList = null;
            bool KeyFound;

            // initialize Expanded Command List to input command line list
            ExpandedCommandLineList = InputCommandLineList;

            // iterate through all keys in collection
            // if arg equals key name then return key value
            foreach (string Command in InputCommandLineList)
            {
                // Split each substring s into arguments and options, delimited by '='
                // ignore opt here, as the macro value will be substituted if found
                (arg, opt) = SplitString(EQUALS, Command);
                KeyFound = false;
                for (int i = 0; i < Macros.GetLength(0); i++)
                {
                    // retrieve key name and value from macros array
                    var key = new {KeyName = Macros[i][0], Value = Macros[i][1]};
                    {
                        // if key is found, expand command line with key value
                        if (key.KeyName == arg)
                        {
                            ExpandedCommandLine += key.Value + SPACE;
                            KeyFound = true;
                            break;
                        }
                    }
                }
                // if key is not found, concatenate substring to expanded command line
                if (!KeyFound)
                    ExpandedCommandLine += Command + SPACE;
            }
            if (ExpandedCommandLine != null)
            {
                // convert non-empty expanded command line string to list
                // arguments are separated in command line by a space
                ExpandedCommandLineList = ExpandedCommandLine.Split(SPACE, StringSplitOptions.RemoveEmptyEntries);
            }

            if (Debug)
            {
                Console.WriteLine("dbg: Expanded command line arguments:");
                foreach (string Command in ExpandedCommandLineList)
                    Console.WriteLine("  " + Command);
            }

            return ExpandedCommandLineList;
        } //end ExpandCommandLineMacros

        static string GetKeyValueFromConfigData(IniData ConfigData, string InitialValue, string section, string name)
        {
            /* search previously read config file data (ConfigData)
             * Inputs
             *   ConfigData          parsed data from configuration ini file
             *   Config file format
             *      [key]
             *      data=value
             * Output
             *   Key value matching input argument key
             */
            string KeyValue = null;

            if (ConfigData != null)
            {
                // Get the SectionData
                KeyDataCollection SectionData = ConfigData[section];

                foreach (KeyData k in SectionData)
                {
                    // if key is found, expand command line with key value
                    if (k.KeyName == name)
                    {
                        KeyValue = k.Value;
                        break;
                    }
                }
            } //end GetKeyValueFromConfigData

            // if key value not found, then return the initial value
            if (KeyValue == null)
                KeyValue = InitialValue;
            
            if (Debug) Console.WriteLine("dbg: key value set for section {0} {1}: {2}", section, name, KeyValue);

            return KeyValue;
        } //end GetKeyValueFromConfigData

        static List<string> GetListFromConfigData(IniData ConfigData, string section)
        {
            /* Retrieve list from a specific section in configuration file
             * Inputs:
             *   ConfigData  data structure previously created with configuration file data
             *   section     section name
             * Outputs:
             *   DataList    list containing data from the specified section in configuration file
             */
            List<string> DataList = new List<string>();

            if (ConfigData != null)
            {
                // Get the SectionData
                KeyDataCollection SectionData = ConfigData[section];

                // build list from all key values in this section
                foreach (KeyData k in SectionData)
                    DataList.Add(k.Value);
            }

            return DataList;
        } //end GetListFromConfigData
    }
}
