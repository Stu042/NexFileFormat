using System.Text;


namespace NexFileFormat;


public class NexHeader {
	public byte[] Next = [0, 0, 0, 0];                      // "Next" string
	public byte[] Version = [0, 0, 0, 0];                   // string with NEX file version, currently "V1.0", "V1.1", or "V1.2"
	public byte IsTwoMeg;                                   // RAM required: 0 = 768k, 1 = 1792k
	public byte Bank16kCount;                               // Number of 16k Banks to Load: 0-112 (see also the byte array at offset 18, which must yield this count)
	public LoadingScreenFlags LoadingScreenInfo;            // Loading-screen blocks in file (bit-flags): 128 = no palette block, 16 = Hi-Colour, 8 = Hi-Res, 4 = Lo-Res, 2 = ULA, 1 = Layer2
	public byte BorderColour;                               // Border Colour: 0-7
	public ushort StackPointer;                             // Stack pointer
	public ushort ProgramCounter;                           // Program counter (0 = don't run, just load)
	public ushort NumberOfExtraFiles;                       // unused
	public byte[] Bank16ksIncluded = new byte[MaxBank16ks]; // byte flag (0/1) of 16k banks included in the file - this array is in regular order 0..111, i.e. bank5 in file will set 1 to header byte at offset 18+5 = 23, but the 16kiB of data for bank 5 are first in the file (order of bank data in file is: 5,2,0,1,3,4,6,7,8,9,10,...,111
	public byte LoadingBar;                                 // Layer2 "loading bar" 0 = OFF, 1 = ON (works only in combination with Layer2 screen data)
	public byte LoadingDelayPerBank;                        // Loading delay per bank (0..255 amount of frames), 0 = no delay
	public byte StartDelay;                                 // Start delay (0..255 amount of frames), 0 = no delay
	public byte PreserveNextRegisters;                      // Preserve current Next-Registers values (0 = reset machine state, 1 = preserve)
	public byte[] RequiredCoreVersion = new byte [3];       // Required core version, three bytes 0..15 "major", 0..15 "minor", 0..255 "subminor" version numbers. (core version is checked only when reported machine-ID is 10 = "Next", on other machine or emulator=8 the latest loaders will skip the check)
	public byte TimexHiRes512X192ModeColour;                // Timex HiRes 512x192 mode colour, encoded as for port 255 = bits 5-3. I.e. values 0, 8, 16, .., 56 (0..7 * 8) When screens 320x256x8 or 640x256x4 are used, this byte is re-used as palette offset for Layer 2 mode, values 0..15
	public byte EntryBank16k;                               // Entry bank = bank to be mapped into slot 3 (0xC000..0xFFFF address space), the "Program Counter" (header offset +14) and "File handle address" (header offset +140) are used by NEX loader after the mapping is set (The default ZX128 has bank 0 mapped after reset, which makes zero value nice default).
	public ushort FileHandleAddress;                        // File handle address: 0 = NEX file is closed by the loader, 1..0x3FFF values (1 recommended) = NEX loader keeps NEX file open and does pass the file handle in BC register, 0x4000..0xFFFF values (for 0xC000..0xFFFF see also "Entry bank") = NEX loader keeps NEX file open and the file handle is written into memory at the desired address.

	public const int MaxBank16ks = 112;

	public bool HasPalette() {
		return LoadingScreenInfo.HasFlag(LoadingScreenFlags.Layer2) || LoadingScreenInfo.HasFlag(LoadingScreenFlags.LoRes) ||
				LoadingScreenInfo.HasFlag(LoadingScreenFlags.HiRes) && !LoadingScreenInfo.HasFlag(LoadingScreenFlags.NoPaletteBlock);
	}
	public bool HasLayer2LoadingScreen() {
		return LoadingScreenInfo.HasFlag(LoadingScreenFlags.Layer2);
	}
	public bool HasUlaLoadingScreen() {
		return LoadingScreenInfo.HasFlag(LoadingScreenFlags.Ula);
	}
	public bool HasLoResLoadingScreen() {
		return LoadingScreenInfo.HasFlag(LoadingScreenFlags.LoRes);
	}
	public bool HasTimexHiResLoadingScreen() {
		return LoadingScreenInfo.HasFlag(LoadingScreenFlags.HiRes);
	}
	public bool HasTimexHiColourLoadingScreen() {
		return LoadingScreenInfo.HasFlag(LoadingScreenFlags.HiRes) && LoadingScreenInfo.HasFlag(LoadingScreenFlags.HiColour);
	}
	public bool HasLayer2HiResLoadingScreen() {
		return LoadingScreenInfo.HasFlag(LoadingScreenFlags.HiRes) && LoadingScreenInfo.HasFlag(LoadingScreenFlags.Layer2);
	}


	public void Load(FileStream file) {
		file.ReadExactly(Next);
		file.ReadExactly(Version);
		IsTwoMeg = Read1(file);
		Bank16kCount = Read1(file);
		LoadingScreenInfo = (LoadingScreenFlags)Read1(file);
		BorderColour = Read1(file);
		StackPointer = Read2(file);
		ProgramCounter = Read2(file);
		NumberOfExtraFiles = Read2(file);
		file.ReadExactly(Bank16ksIncluded);
		LoadingBar = Read1(file);
		LoadingDelayPerBank = Read1(file);
		StartDelay = Read1(file);
		PreserveNextRegisters = Read1(file);
		file.ReadExactly(RequiredCoreVersion);
		TimexHiRes512X192ModeColour = Read1(file);
		EntryBank16k = Read1(file);
		FileHandleAddress = Read2(file);
	}

	public void Display() {
		Console.WriteLine($"Next:\t\t\t\t{Encoding.ASCII.GetString(Next)}");
		Console.WriteLine($"Version:\t\t\t{Encoding.ASCII.GetString(Version)}");
		Console.WriteLine($"IsTwoMeg:\t\t\t{IsTwoMeg}");
		Console.WriteLine($"Bank16kCount:\t\t\t{Bank16kCount}");
		Console.WriteLine($"LoadingScreenInfo:\t\t{LoadingScreenInfo}");
		Console.WriteLine($"BorderColour:\t\t\t{BorderColour}");
		Console.WriteLine($"StackPointer:\t\t\t{StackPointer:X4}");
		Console.WriteLine($"ProgramCounter:\t\t\t{ProgramCounter:X4}");
		Console.WriteLine($"NumberOfExtraFiles:\t\t{NumberOfExtraFiles}");

		Console.Write("BanksIncluded:\t\t\t");
		for (var i = 0; i < Bank16ksIncluded.Length; i++) {
			if (Bank16ksIncluded[i] == 1) {
				Console.Write($"{i} ");
			}
		}
		Console.WriteLine();

		Console.WriteLine($"LoadingBar:\t\t\t{LoadingBar}");
		Console.WriteLine($"LoadingDelayPerBank:\t\t{LoadingDelayPerBank}");
		Console.WriteLine($"StartDelay:\t\t\t{StartDelay}");
		Console.WriteLine($"PreserveNextRegisters:\t\t{PreserveNextRegisters}");

		Console.Write("RequiredCoreVersion:\t\t");
		foreach (var i in RequiredCoreVersion) {
			Console.Write($"{i} ");
		}
		Console.WriteLine();

		Console.WriteLine($"TimexHiRes512X192ModeColour:\t{TimexHiRes512X192ModeColour}");
		Console.WriteLine($"EntryBank:\t\t\t{EntryBank16k}");
		Console.WriteLine($"FileHandleAddress:\t\t{FileHandleAddress}");
	}

	private byte Read1(FileStream file) {
		var buf1 = new byte[1];
		file.ReadExactly(buf1);
		return buf1[0];
	}
	private ushort Read2(FileStream file) {
		var buf2 = new byte[2];
		file.ReadExactly(buf2);
		return (ushort)(buf2[0] + buf2[1] * 256);
	}
}
