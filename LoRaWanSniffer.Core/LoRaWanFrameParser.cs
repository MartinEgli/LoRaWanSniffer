using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace LoRaWanSniffer.Core;

public static partial class LoRaWanFrameParser
{
    public static SniffPacket? TryParseReceiveLine(string line, string lastRssi = "", string lastSnr = "")
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        var loggedFrame = LoggedFrameRegex().Match(trimmed);
        if (loggedFrame.Success)
        {
            var bytes = ParseHexBytes(loggedFrame.Groups["hex"].Value);
            var packet = ParseLoRaWanBytes(bytes, lastRssi, lastSnr, trimmed);
            packet.Direction = trimmed.StartsWith("TX", StringComparison.OrdinalIgnoreCase) ? PacketDirection.Tx : packet.Direction;
            packet.DeviceName = loggedFrame.Groups["device"].Success ? loggedFrame.Groups["device"].Value : "";
            packet.Message = trimmed;
            return packet;
        }

        var queuedTx = QueuedTxRegex().Match(trimmed);
        if (queuedTx.Success)
        {
            return new SniffPacket
            {
                Direction = PacketDirection.Tx,
                DeviceName = queuedTx.Groups["device"].Value,
                MType = PacketEnumExtensions.ParseMessageType(queuedTx.Groups["mtype"].Value),
                DevAddr = queuedTx.Groups["devaddr"].Value,
                FCnt = queuedTx.Groups["fcnt"].Value,
                FPort = queuedTx.Groups["fport"].Value,
                PayloadHex = queuedTx.Groups["payload"].Value.Trim(),
                Rssi = lastRssi,
                Snr = lastSnr,
                Message = trimmed
            };
        }

        var hexWithRssi = HexWithRssiRegex().Match(trimmed);
        if (hexWithRssi.Success)
        {
            var bytes = ParseHexBytes(hexWithRssi.Groups["hex"].Value);
            return ParseLoRaWanBytes(
                bytes,
                rssi: hexWithRssi.Groups["rssi"].Value,
                snr: hexWithRssi.Groups["snr"].Value,
                fallbackMessage: trimmed);
        }

        var dataHex = DataHexRegex().Match(trimmed);
        if (dataHex.Success)
        {
            var bytes = ParseHexBytes(dataHex.Groups["hex"].Value);
            return ParseLoRaWanBytes(bytes, lastRssi, lastSnr, trimmed);
        }

        var plainHex = PlainHexRegex().Match(trimmed);
        if (plainHex.Success)
        {
            var bytes = ParseHexBytes(trimmed);
            return ParseLoRaWanBytes(bytes, lastRssi, lastSnr, trimmed);
        }

        return new SniffPacket
        {
            Message = trimmed,
            Rssi = lastRssi,
            Snr = lastSnr
        };
    }

    private static SniffPacket ParseLoRaWanBytes(byte[] bytes, string rssi, string snr, string fallbackMessage)
    {
        if (bytes.Length == 0)
        {
            return new SniffPacket { Message = fallbackMessage, Rssi = rssi, Snr = snr };
        }

        var mType = GetMType(bytes[0]);
        var rawHex = ToHex(bytes);

        if (mType == LoRaWanMessageType.JoinRequest && bytes.Length >= 23)
        {
            return new SniffPacket
            {
                MType = mType,
                JoinEui = ToHex(bytes.AsSpan(1, 8), reverse: true),
                DevEui = ToHex(bytes.AsSpan(9, 8), reverse: true),
                Mic = ToHex(bytes.AsSpan(bytes.Length - 4, 4)),
                RawHex = rawHex,
                Rssi = rssi,
                Snr = snr,
                Message = "Join request"
            };
        }

        if (IsDataFrame(mType) && bytes.Length >= 12)
        {
            var fCtrl = bytes[5];
            var fOptsLen = fCtrl & 0x0f;
            var fPortIndex = 8 + fOptsLen;
            var payloadHex = "";
            var fPort = "";

            if (fPortIndex < bytes.Length - 4)
            {
                fPort = bytes[fPortIndex].ToString(CultureInfo.InvariantCulture);
                var payloadStart = fPortIndex + 1;
                var payloadLength = bytes.Length - 4 - payloadStart;
                if (payloadLength > 0)
                {
                    payloadHex = ToHex(bytes.AsSpan(payloadStart, payloadLength));
                }
            }

            var fCnt = bytes[6] | (bytes[7] << 8);
            return new SniffPacket
            {
                MType = mType,
                DevAddr = ToHex(bytes.AsSpan(1, 4), reverse: true),
                FCnt = fCnt.ToString(CultureInfo.InvariantCulture),
                FPort = fPort,
                PayloadHex = payloadHex,
                Mic = ToHex(bytes.AsSpan(bytes.Length - 4, 4)),
                RawHex = rawHex,
                Rssi = rssi,
                Snr = snr,
                Message = $"fctrl=0x{fCtrl:x2} fopts_len={fOptsLen}"
            };
        }

        return new SniffPacket
        {
            MType = mType,
            RawHex = rawHex,
            PayloadHex = LooksLikeRadioHead(bytes) ? ToHex(bytes.AsSpan(4)) : "",
            Rssi = rssi,
            Snr = snr,
            Message = LooksLikeRadioHead(bytes) ? DecodeAsciiPayload(bytes.AsSpan(4)) : fallbackMessage
        };
    }

    private static bool IsDataFrame(LoRaWanMessageType mType) =>
        mType is LoRaWanMessageType.UnconfirmedDataUp or
            LoRaWanMessageType.UnconfirmedDataDown or
            LoRaWanMessageType.ConfirmedDataUp or
            LoRaWanMessageType.ConfirmedDataDown;

    private static LoRaWanMessageType GetMType(byte mhdr) =>
        ((mhdr & 0xe0) >> 5) switch
        {
            0 => LoRaWanMessageType.JoinRequest,
            1 => LoRaWanMessageType.JoinAccept,
            2 => LoRaWanMessageType.UnconfirmedDataUp,
            3 => LoRaWanMessageType.UnconfirmedDataDown,
            4 => LoRaWanMessageType.ConfirmedDataUp,
            5 => LoRaWanMessageType.ConfirmedDataDown,
            6 => LoRaWanMessageType.RejoinRequest,
            7 => LoRaWanMessageType.Proprietary,
            _ => LoRaWanMessageType.Unknown
        };

    private static bool LooksLikeRadioHead(byte[] bytes) =>
        bytes.Length > 4 && bytes[0] == 0xff && bytes[1] == 0xff;

    private static string DecodeAsciiPayload(ReadOnlySpan<byte> bytes)
    {
        var builder = new StringBuilder(bytes.Length);
        foreach (var value in bytes)
        {
            builder.Append(value is >= 32 and <= 126 ? (char)value : '.');
        }

        return builder.ToString();
    }

    private static byte[] ParseHexBytes(string text)
    {
        var matches = HexByteRegex().Matches(text);
        var bytes = new byte[matches.Count];
        for (var index = 0; index < matches.Count; index++)
        {
            bytes[index] = Convert.ToByte(matches[index].Value, 16);
        }

        return bytes;
    }

    private static string ToHex(byte[] bytes) => ToHex(bytes.AsSpan());

    private static string ToHex(ReadOnlySpan<byte> bytes, bool reverse = false)
    {
        var builder = new StringBuilder(bytes.Length * 2);
        if (reverse)
        {
            for (var index = bytes.Length - 1; index >= 0; index--)
            {
                builder.Append(bytes[index].ToString("x2", CultureInfo.InvariantCulture));
            }
        }
        else
        {
            foreach (var value in bytes)
            {
                builder.Append(value.ToString("x2", CultureInfo.InvariantCulture));
            }
        }

        return builder.ToString();
    }

    [GeneratedRegex(@"Data:\s+\(HEX:\)\s+(?<hex>(?:[0-9a-fA-F]{2}\s*)+)")]
    private static partial Regex DataHexRegex();

    [GeneratedRegex(@"(?:^|\s)device=(?<device>[^\s]+).*?(?:^|\s)raw_hex=(?<hex>(?:[0-9a-fA-F]{2}\s*)+)")]
    private static partial Regex LoggedFrameRegex();

    [GeneratedRegex(@"(?:^|\s)device=(?<device>[^\s]+).*?(?:^|\s)devaddr=(?<devaddr>[0-9a-fA-F]+).*?(?:^|\s)mtype=(?<mtype>[^\s]+).*?(?:^|\s)fcnt=(?<fcnt>\d+).*?(?:^|\s)fport=(?<fport>\d+).*?(?:^|\s)payload_hex=(?<payload>(?:[0-9a-fA-F]{2}\s*)+)")]
    private static partial Regex QueuedTxRegex();

    [GeneratedRegex(@"^(?<hex>(?:[0-9a-fA-F]{2}\s+)+),(?<rssi>-?\d+),(?<snr>-?\d+)$")]
    private static partial Regex HexWithRssiRegex();

    [GeneratedRegex(@"^(?:[0-9a-fA-F]{2}\s*){8,}$")]
    private static partial Regex PlainHexRegex();

    [GeneratedRegex(@"\b[0-9a-fA-F]{2}\b")]
    private static partial Regex HexByteRegex();
}
