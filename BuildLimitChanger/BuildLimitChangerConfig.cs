using OnixRuntime.Api.OnixClient;
namespace BuildLimitChanger {
    public partial class BuildLimitChangerConfig : OnixModuleSettingRedirector {
        [Category("Overworld")]

            [Value(-64)]
            [MinMax(-2048, 2048)]
            [Name("Minimum", "The bottom build limit")]
            public partial int OverworldMin { get; set; }
            [Value(320)]
            [MinMax(-2048, 2048)]
            [Name("Maximum", "The top build limit")]
            public partial int OverworldMax { get; set; }

        [Category("Nether")]

            [Value(0)]
            [MinMax(-2048, 2048)]
            [Name("Minimum", "The bottom build limit")]
            public partial int NetherMin { get; set; }
            [Value(128)]
            [MinMax(-2048, 2048)]
            [Name("Maximum", "The top build limit")]
            public partial int NetherMax { get; set; }

        [Category("End")]

            [Value(0)]
            [MinMax(-2048, 2048)]
            [Name("Minimum", "The bottom build limit")]
            public partial int EndMin { get; set; }
            [Value(256)]
            [MinMax(-2048, 2048)]
            [Name("Maximum", "The top build limit")]
            public partial int EndMax { get; set; }

    }
}