using System.Text.Json.Serialization;

namespace Meterstand.Models
{
    /// <summary>
    /// Data transfer object representing a single power/gas record returned by the API.
    /// Property names are mapped to the API field names using JsonPropertyName attributes.
    /// </summary>
    public class GasPowerDto
    {
        /// <summary>
        /// Time in format yyyy-mm-dd hh:mm:ss
        /// </summary>
        [JsonPropertyName("TIMESTAMP_lOCAL")]
        public string? TimestampLocal { get; set; }

        /// <summary>
        /// UTC timestamp
        /// </summary>
        [JsonPropertyName("TIMESTAMP_UTC")]
        public long? TimestampUtc { get; set; }

        /// <summary>
        /// Consumption of KWH during low (dal) period. Meter code 181.
        /// </summary>
        [JsonPropertyName("CONSUMPTION_KWH_LOW")]
        public decimal? ConsumptionKwhLow { get; set; }

        /// <summary>
        /// Consumption of KWH during high (piek) period. Meter code 182.
        /// </summary>
        [JsonPropertyName("CONSUMPTION_KWH_HIGH")]
        public decimal? ConsumptionKwhHigh { get; set; }

        /// <summary>
        /// Production of KWH during low (dal) period. Meter code 281.
        /// </summary>
        [JsonPropertyName("PRODUCTION_KWH_LOW")]
        public decimal? ProductionKwhLow { get; set; }

        /// <summary>
        /// Production of KWH during high (piek) period. Meter code 282.
        /// </summary>
        [JsonPropertyName("PRODUCTION_KWH_HIGH")]
        public decimal? ProductionKwhHigh { get; set; }

        /// <summary>
        /// The consumption in kilo Watt hour (kWh) during this period.
        /// </summary>
        [JsonPropertyName("CONSUMPTION_DELTA_KWH")]
        public decimal? ConsumptionDeltaKwh { get; set; }

        /// <summary>
        /// The production in kilo Watt hour (kWh) during this period.
        /// </summary>
        [JsonPropertyName("PRODUCTION_DELTA_KWH")]
        public decimal? ProductionDeltaKwh { get; set; }

        /// <summary>
        /// High or low period for production of consumption of kWh. Low = D, High = P
        /// </summary>
        [JsonPropertyName("TARIFCODE")]
        public string? TariffCode { get; set; }

        /// <summary>
        /// Consumption of gas in M3.
        /// </summary>
        [JsonPropertyName("CONSUMPTION_GAS_M3")]
        public decimal? ConsumptionGasM3 { get; set; }

        /// <summary>
        /// Consumption of gas in M3 during the period.
        /// </summary>
        [JsonPropertyName("CONSUMPTION_GAS_DELTA_M3")]
        public decimal? ConsumptionGasDeltaM3 { get; set; }

        public decimal? ConsumptionKwhTotal =>
            (ConsumptionKwhLow ?? 0) + (ConsumptionKwhHigh ?? 0);

        public decimal? ProductionKwhTotal =>
            (ProductionKwhLow ?? 0) + (ProductionKwhHigh ?? 0);
    }
}
