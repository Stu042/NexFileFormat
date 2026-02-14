namespace NexFileFormat;


internal class Program {
	static void Main(string[] args) {
		var cmdline = new CommandLine(args);
		if (!cmdline.Validated) {
			Environment.Exit(1);
		}
		var nex = new Nex(cmdline.Conf);
		nex.Load("kingdom.nex");
		nex.Display();
	}
}


public class CommandLine {
	public class Config {
		public bool ShowHeader = false;
		public bool ShowAllBanks = false;
		public bool ShowBank16k = false;
		public bool ShowDisassembly = false;
		public int? Bank16kNumber = null;
	}
	public Config Conf;
	public bool Validated;

	public CommandLine(string[] args) {
		Validated = false;
		Conf = new Config();
		foreach(var a in args) {
			switch (a.ToLower()) {
				case "header":
				case "h":
					Conf.ShowHeader = true;
					break;
				case "allbanks":
				case "ab":
					Conf.ShowAllBanks = true;
					break;
				case "bank":
				case "b":
					Conf.ShowBank16k = true;
					break;
				case "disassemble":
				case "dis":
				case "d":
					Conf.ShowDisassembly = true;
					break;
				default:
					if (int.TryParse(a, out var num)) {
						Conf.Bank16kNumber = num;
						break;
					}
					Console.WriteLine($"Unknown argument: {a}");
					break;
			}
		}
		Validate();
	}

	private void Validate() {
		Validated = true;
		if (Conf.ShowBank16k && !Conf.Bank16kNumber.HasValue) {
			Console.WriteLine("Bank number must also be specified with b or bank");
			Validated = false;
		}
		if (Conf.ShowDisassembly && !Conf.Bank16kNumber.HasValue) {
			Console.WriteLine("Bank number must also be specified with d, dis or disassemble");
			Validated = false;
		}
	}
}
