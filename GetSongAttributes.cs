using System;
using System.Text.RegularExpressions;
using Windows.ApplicationModel.Wallet;
using System.IO;

namespace nsAATB
{
    public partial class clMain
    {
        static string GetTrackBitrate(string AudioFilePath)
        {
            /* Calculates the audio bit rate of an audio file
             * Inputs:
             *   AudioFilePath  pathname of audio file
             * Calls external program:
             *   sox (Sound Output eXchange utility)
             *     --info : returns information on audio files
             *     -b : returns audio bitrate, e.g 24 = 24bit
             *     -r : returns sample rate, e.g. 48000 = 48Khz
             * Outputs:
             *   Audio file bitrate in format <bitlength-samplerate>
             *   e.g, 24-48
             */
            string
                BitLength,
                SampleRate,
                BitRate,
                ExternalProgram,
                ExternalArguments,
                ExternalOutput;

            ExternalProgram = "sox.exe";

            // get bit length
            ExternalArguments = "--info"
                              + " -b"
                              + SPACE + DBLQ + AudioFilePath + DBLQ;
            ExternalOutput = RunProcess(ExternalProgram, ExternalArguments);
            // trim newline character from end
            BitLength = ExternalOutput.TrimEnd();

            // get sample rate
            ExternalArguments = "--info"
                              + " -r"
                              + SPACE + DBLQ + AudioFilePath + DBLQ;
            ExternalOutput = RunProcess(ExternalProgram, ExternalArguments);
            // extract first two characters to get sample rate in thousands
            SampleRate = ExternalOutput[..2];

            // assemble bitrate
            BitRate = BitLength + HYPHEN + SampleRate;
            return BitRate;
        } // end GetTrackBitrate

        static string GetTrackDuration(string AudioFilePath)
        {
            /* Calculates the duration of an audio file
             * Inputs:
             *   AudioFilePath  input audio file path
             *   Note: This procedure does not verify input audio file format. If input
             *   file is in an unsupported format, it will fail gracefully and return null
             * Calls external program:
             *   MediaInfo utility (CLI version)
             *     --Inform=Audio;%Duration% : returns duration of audio file in milliseconds
             *       (e.g. "68567" = 68.567 secs) An invalid input returns nothing
             *     Note from command line: MediaInfo --Inform=Audio;"%Duration"
             * Outputs:
             *   Returns audio file duration in seconds
             */
            string
                ExternalProgram,
                ExternalArguments,
                ExternalOutput,
                DurationMsec;

            ExternalProgram = "Mediainfo.exe";
            ExternalArguments = "--Inform=Audio;%Duration%"
                              + SPACE + DBLQ + AudioFilePath + DBLQ;
            // run external program
            // output is a string representing song duration in milliseconds
            ExternalOutput = RunProcess(ExternalProgram, ExternalArguments);

            // check for invalid output - perhaps using GUI instead of CLI version of MediaInfo
            if (ExternalOutput.Length == 0)
            {
                Log.WriteLine("*** MediaInfo does not return track duration, are you using the CLI version?");
                Environment.Exit(0);
            }
            // remove trailing spaces
            DurationMsec = Regex.Replace(ExternalOutput, @"\s*$", "");
            if (Debug) Console.WriteLine("dbg: Track Duration: " + DurationMsec);

            return DurationMsec;
        } // end GetTrackDuration

        static bool CheckTrackedAudioBitrate(clDirInfo Dir, FileInfo[] WAVFileList)
        {
            /*
             * Checks that all audio files in a directory have the same bitrate and
             *   the song bitrate equals the directory bitrate.
             *   Note the tracked audio directory name = bitrate, e.g. 24-48
             *   Only allowable bitrates are defined in AudioBitrates array
             * Inputs:
             *   clDirInfo Dir  object containing directory information
             *   WAVFileList  array of FileInfo objects for WAV files in the directory
             * Outputs:
             *   Boolean value indicating whether all audio files have the same bitrate
             */
            bool WAVBitrateMatch = true;
            string WAVFileBitrate;

            foreach (FileInfo WAVFile in WAVFileList)
            {
                WAVFileBitrate = GetTrackBitrate(WAVFile.FullName);
                if (WAVFileBitrate != Dir.Bitrate)
                {
                    Log.WriteLine("*** Bitrate mismatch for file: " + WAVFile.Name
                                + " (" + WAVFileBitrate + ")");
                    WAVBitrateMatch = false;
                }
            }
            return WAVBitrateMatch;
        }

        static bool CheckRawAudioBitrate(clDirInfo Dir, FileInfo[] WAVFileList)
        {
            /*
             * Checks that all audio files in raw directory have the same bitrate and
             *   the file bitrate is contained in AudioBitrates array
             *   Note: the Dir.Bitrate is "Raw" so cannot be used for comparison
             * Inputs:
             *   clDirInfo Dir  object containing directory information
             *   WAVFileList  array of FileInfo objects for WAV files in the directory
             * Outputs:
             *   Boolean value indicating whether all audio files have the same bitrate
             */
            bool ValidBitrate = true;
            string FirstTrackBitrate = null,
                   WAVFileBitrate;

            foreach (FileInfo WAVFile in WAVFileList)
            {
                WAVFileBitrate = GetTrackBitrate(WAVFile.FullName);
                // check for bitrate mismatch between files
                if (FirstTrackBitrate == null)
                {
                    FirstTrackBitrate = WAVFileBitrate;
                }
                else if (WAVFileBitrate != FirstTrackBitrate)
                {
                    Log.WriteLine("*** Bitrate mismatch for file: " + WAVFile.Name
                                + " (" + WAVFileBitrate + ")");
                    ValidBitrate = false;
                }
                // check for bitrate validity against allowable bitrates
                if (!AudioBitrates.Contains(WAVFileBitrate))
                {
                    Log.WriteLine("*** Invalid bitrate for file: " + WAVFile.Name
                                + " (" + WAVFileBitrate + ")");
                    ValidBitrate = false;
                }
            }
            return ValidBitrate;

        } // end CheckAudioBitrate
    }
}