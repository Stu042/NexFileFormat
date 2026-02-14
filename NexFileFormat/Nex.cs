namespace NexFileFormat;


public class Nex {
	private CommandLine.Config _conf;
	public NexHeader Header;
	public byte[] Palette = new byte [512];
	public byte[] Layer2LoadingScreen = new byte [49152];
	public byte[] UlaLoadingScreen = new byte [6912];
	public byte[] LoResLoadingScreen = new byte [12288];
	public byte[] TimexHiResLoadingScreen = new byte [12288];
	public byte[] TimexHiColourLoadingScreen = new byte [12288];
	public byte[] Layer2HiResLoadingScreen = new byte [81920];
	public byte[] CopperCode = new byte [2048];
	public Dictionary<int, byte[]> Banks = new Dictionary<int, byte[]>();	// order is 5,2,0,1,3,4,6,7,8,9,10,...,111


	public Nex(CommandLine.Config conf) {
		_conf = conf;
	}

	public void Load(string filename) {
		Header = new NexHeader();
		using var file = File.Open(filename, FileMode.Open);
		Header.Load(file);
		file.Seek(512, SeekOrigin.Begin);
		if (Header.HasPalette()) {	// load next 512 as palette
			file.ReadExactly(Palette);
		}
		if (Header.HasLayer2LoadingScreen()) {
			file.ReadExactly(Layer2LoadingScreen);
		}
		if (Header.HasUlaLoadingScreen()) {
			file.ReadExactly(UlaLoadingScreen);
		}
		if (Header.HasLoResLoadingScreen()) {
			file.ReadExactly(LoResLoadingScreen);
		}
		if (Header.HasTimexHiResLoadingScreen()) {
			file.ReadExactly(TimexHiResLoadingScreen);
		}
		if (Header.HasTimexHiColourLoadingScreen()) {
			file.ReadExactly(TimexHiColourLoadingScreen);
		}
		if (Header.HasLayer2HiResLoadingScreen()) {
			file.ReadExactly(TimexHiColourLoadingScreen);
		}
		if (Header.HasLayer2HiResLoadingScreen()) {
			file.ReadExactly(Layer2HiResLoadingScreen);
		}
		// if (Header.HasCopper()) {	// how do we know if this is the case... check if v1.3 first
		// 	file.ReadExactly(CopperCode);
		// }
		for (var i = 0; i < Header.Bank16kCount; i++) {	// order 5,2,0,1,3,4,6,7,8,9,10,...,111
			// var bankIndex = BankNIndex(i) switch {
			// 	0 => 5,
			// 	1 => 2,
			// 	2 => 0,
			// 	3 => 1,
			// 	4 => 3,
			// 	5 => 4,
			// 	_ => i
			// };
			var bankIndex = BankNIndex(i);
			Banks[bankIndex] = new byte[16384];
			file.ReadExactly(Banks[bankIndex]);
		}
		var unreadBytes = file.Length - file.Position;
		if (unreadBytes > 0) {
			Console.WriteLine($"Bytes not read: {unreadBytes}");
		}
	}

	// Return bank index at active index n in Header.BanksIncluded
	private int BankNIndex(int n) {
		for (var i = 0; i < Header.Bank16ksIncluded.Length; i++) {
			if (Header.Bank16ksIncluded[i] > 0) {
				if (n == 0) {
					return i;
				}
				n--;
			}
		}
		return -1;
	}

	public void Display() {
		if (_conf.ShowHeader) {
			Header.Display();
			Console.WriteLine();
		}
		if (_conf.ShowAllBanks) {
			DisplayIncludedBanks();
		}
		if (_conf.ShowDisassembly && _conf.Bank16kNumber.HasValue) {
			Disassemble(_conf.Bank16kNumber.Value, showAddr: true, showTStates: true);
		}
	}

	private void Disassemble(int bankIndex, bool showAddr, bool showTStates) {
		if (!Banks.ContainsKey(bankIndex)) {
			Console.WriteLine($"Bank index {bankIndex} is not part of this file.");
			return;
		}
		ushort offset = 0;
		ushort memAddr = 0x8000;
		while (offset < 0x1000) {
			var instruction = Disassembler.Disassemble(Banks[bankIndex], offset, memAddr);
			var bytes = Banks[bankIndex][offset..(offset + instruction.bytes)];
			var ascii = GetPossibleAscii(bytes);
			offset += instruction.bytes;
			memAddr = instruction.next_addr_1 ?? memAddr;
			if (showAddr) {
				Console.Write($"{instruction.addr:X}h  ");
			}
			Console.Write($"{instruction.Asm,-15}");
			if (showTStates) {
				Console.Write($"\t; T-States {instruction.t_states,-2}/ {instruction.t_states2,-2}");
			}
			Console.WriteLine($" - {new string(ascii)}");
		}
	}

	private void DisplayIncludedBanks() {
		for (var i = 0; i < Header.Bank16kCount; i++) {
			var bank = BankNIndex(i);
			DisplayBank(bank);
		}
	}

	private void DisplayBank(int n) {
		const int lineWidth = 16;
		var bytes = new byte[lineWidth];
		var bank = Banks[n];
		var title = $"Bank16k {n}";
		Console.WriteLine(title);
		Console.WriteLine(new string('-', title.Length));
		for (var i=0; i < bank.Length; i++) {
			var b =  bank[i];
			bytes[i % lineWidth] = b;
			if (i % lineWidth == 0) {
				Console.Write($"{i:X4}  ");
			}
			if ((i+1) % lineWidth == 0) {
				Console.Write($"{b:X2}");
				Console.Write("     ");
				DisplayPossibleAscii(bytes);
				Console.WriteLine();
			} else {
				Console.Write($"{b:X2} ");
			}
		}
		Console.WriteLine("\n");
	}

	private void DisplayPossibleAscii(byte[] bytes) {
		var ascii = GetPossibleAscii(bytes);
		Console.Write(ascii);
	}
	private char[] GetPossibleAscii(byte[] bytes) {
		var ascii = new char[bytes.Length];
		var i = 0;
		foreach(var b in bytes) {
			var c = '.';
			if (IsVisibleAscii(b)) {
				c = (char)b;
			}
			ascii[i++] = c;
		}
		return ascii;
	}

	private bool IsVisibleAscii(byte b) {
		return b >= 32 && b <= 126;
	}
}


[Flags]
public enum LoadingScreenFlags : byte {
	NoPaletteBlock = 128,
	HiColour = 16,
	HiRes = 8,
	LoRes = 4,
	Ula = 2,
	Layer2 = 1
}