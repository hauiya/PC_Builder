using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using ExcelDataReader;
using PCManagement.Application.Common.Exceptions;
using PCManagement.Application.Import.Abstractions;
using PCManagement.Application.Import.Models;
using ValidationException = PCManagement.Application.Common.Exceptions.ValidationException;

namespace PCManagement.Infrastructure.Import;

/// <summary>Excel 2007+ (.xlsx, .xlsm) bằng ClosedXML – đọc sheet đầu tiên có dữ liệu.</summary>
public class ExcelFileReader : IFileReader
{
    public bool HoTro(string duoiFile) => duoiFile is ".xlsx" or ".xlsm";

    public Task<BangDuLieuTho> DocAsync(string duongDan, CancellationToken ct = default) => Task.Run(() =>
    {
        using var fs = DocFile.Mo(duongDan);
        using var wb = DocFile.Doc(() => new XLWorkbook(fs));
        var ws = wb.Worksheets.FirstOrDefault(w => w.RangeUsed() is not null)
                 ?? throw new ValidationException("File Excel không có dữ liệu.");
        var vung = ws.RangeUsed()!;
        var cotDau = vung.FirstColumn().ColumnNumber();
        var cotCuoi = vung.LastColumn().ColumnNumber();

        var cacDong = new List<(int, IReadOnlyList<string?>)>();
        foreach (var row in vung.Rows())
        {
            ct.ThrowIfCancellationRequested();
            var o = new string?[cotCuoi - cotDau + 1];
            for (var c = cotDau; c <= cotCuoi; c++)
            {
                var cell = row.WorksheetRow().Cell(c);
                o[c - cotDau] = cell.Value.Type switch
                {
                    XLDataType.Blank => null,
                    XLDataType.Number => cell.Value.GetNumber().ToString(CultureInfo.InvariantCulture),
                    XLDataType.DateTime => cell.Value.GetDateTime().ToString("dd/MM/yyyy"),
                    _ => cell.GetFormattedString(),
                };
            }
            cacDong.Add((row.RowNumber(), o));
        }
        return BangTho.Tao(Path.GetFileName(duongDan), cacDong);
    }, ct);
}

/// <summary>Excel 97-2003 (.xls) bằng ExcelDataReader.</summary>
public class XlsFileReader : IFileReader
{
    static XlsFileReader() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public bool HoTro(string duoiFile) => duoiFile == ".xls";

    public Task<BangDuLieuTho> DocAsync(string duongDan, CancellationToken ct = default) => Task.Run(() =>
    {
        using var fs = DocFile.Mo(duongDan);
        using var reader = DocFile.Doc(() => ExcelReaderFactory.CreateReader(fs));
        var cacDong = new List<(int, IReadOnlyList<string?>)>();
        var soDong = 0;
        while (reader.Read())
        {
            ct.ThrowIfCancellationRequested();
            soDong++;
            var o = new string?[reader.FieldCount];
            for (var c = 0; c < reader.FieldCount; c++)
            {
                o[c] = reader.GetValue(c) switch
                {
                    null => null,
                    double d => d.ToString(CultureInfo.InvariantCulture),
                    DateTime t => t.ToString("dd/MM/yyyy"),
                    var v => Convert.ToString(v, CultureInfo.InvariantCulture),
                };
            }
            cacDong.Add((soDong, o));
        }
        return BangTho.Tao(Path.GetFileName(duongDan), cacDong);
    }, ct);
}

/// <summary>CSV: tự nhận dấu phân cách (, ; tab) và bảng mã (UTF-8 hoặc Windows-1258 của Excel tiếng Việt).</summary>
public class CsvFileReader : IFileReader
{
    static CsvFileReader() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public bool HoTro(string duoiFile) => duoiFile == ".csv";

    public Task<BangDuLieuTho> DocAsync(string duongDan, CancellationToken ct = default) => Task.Run(() =>
    {
        byte[] bytes;
        using (var fs = DocFile.Mo(duongDan))
        using (var ms = new MemoryStream())
        {
            fs.CopyTo(ms);
            bytes = ms.ToArray();
        }
        string noiDung;
        try
        {
            noiDung = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            noiDung = Encoding.GetEncoding(1258).GetString(bytes);
        }

        var cauHinh = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = false, DetectDelimiter = true, BadDataFound = null, MissingFieldFound = null,
        };
        using var parser = new CsvParser(new StringReader(noiDung), cauHinh);
        var cacDong = new List<(int, IReadOnlyList<string?>)>();
        while (parser.Read())
        {
            ct.ThrowIfCancellationRequested();
            cacDong.Add((parser.Row, parser.Record ?? []));
        }
        return BangTho.Tao(Path.GetFileName(duongDan), cacDong);
    }, ct);
}

internal static class DocFile
{
    /// <summary>Mở file chỉ đọc, cho phép Excel đang mở cùng lúc. Người gọi phải dispose (dùng using).</summary>
    public static FileStream Mo(string duongDan)
    {
        try
        {
            return new FileStream(duongDan, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        }
        catch (IOException ex)
        {
            throw new BusinessException("Không mở được file. Hãy đóng file trong Excel rồi thử lại.", ex);
        }
    }

    /// <summary>Đổi lỗi của thư viện đọc file thành thông báo dễ hiểu.</summary>
    public static T Doc<T>(Func<T> doc)
    {
        try
        {
            return doc();
        }
        catch (Exception ex) when (ex is not BusinessException and not OperationCanceledException)
        {
            throw new BusinessException("File bị hỏng hoặc không đúng định dạng: " + ex.Message, ex);
        }
    }
}
