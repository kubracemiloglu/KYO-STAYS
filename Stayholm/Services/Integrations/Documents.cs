using ClosedXML.Excel;
using Stayholm.Dtos.ReservationDtos;
using System.Diagnostics;
using System.Net;
namespace Stayholm.Services.Integrations;
public static class Documents
{
    public static byte[] Excel(IEnumerable<ResultReservationDto> rows){
        using var book=new XLWorkbook();
        var sheet=book.AddWorksheet("KYO STAYS");
        var labels=new[]{"Code","Stay","Guest","Arrival","Departure","Guests","Status","Night JPY","Total JPY"};
        for(int j=0;j<labels.Length;j++)sheet.Cell(1,j+1).Value=labels[j];
        int n=1;
        foreach(var r in rows){
            n++;sheet.Cell(n,1).Value=r.ReservationCode;sheet.Cell(n,2).Value=r.HouseTitle;sheet.Cell(n,3).Value=r.UserName;
            sheet.Cell(n,4).Value=r.CheckInDate;sheet.Cell(n,5).Value=r.CheckOutDate;sheet.Cell(n,6).Value=r.GuestCount;
            sheet.Cell(n,7).Value=r.Status;sheet.Cell(n,8).Value=r.PricePerNight;sheet.Cell(n,9).Value=r.TotalPrice;
        }
        sheet.Row(1).Style.Fill.BackgroundColor=XLColor.FromHtml("#792D42");sheet.Row(1).Style.Font.FontColor=XLColor.White;
        sheet.SheetView.FreezeRows(1);sheet.Columns(1,9).Width=22;sheet.Column(2).Width=48;sheet.RangeUsed()!.SetAutoFilter();
        using var output=new MemoryStream();book.SaveAs(output);return output.ToArray();
    }
    static readonly SemaphoreSlim Slots=new(2);
    public static async Task<byte[]> Pdf(string body,CancellationToken ct){
        var chrome=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Google","Chrome","Application","chrome.exe");
        if(!File.Exists(chrome))throw new InvalidOperationException("Chrome");
        using var limit=CancellationTokenSource.CreateLinkedTokenSource(ct);limit.CancelAfter(25000);
        await Slots.WaitAsync(limit.Token);
        var dir=Directory.CreateTempSubdirectory("kyo-");
        try{
            var source=Path.Combine(dir.FullName,"document.html");var pdf=Path.Combine(dir.FullName,"document.pdf");
            await File.WriteAllTextAsync(source,"<!doctype html><meta charset=utf-8><meta http-equiv=Content-Security-Policy content=\"default-src 'none';style-src 'unsafe-inline'\"><style>@page{margin:23mm}h1{font:32px Georgia;color:#792d42;border-bottom:1px solid #dca;padding-bottom:20px}article{font:16px/1.9 Arial;white-space:pre-wrap;overflow-wrap:anywhere}</style><h1>花　KYO STAYS</h1><article>"+WebUtility.HtmlEncode(body)+"</article>",limit.Token);
            var start=new ProcessStartInfo(chrome){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden};
            foreach(var arg in new[]{"--headless","--disable-background-networking","--no-first-run","--disable-sync","--no-pdf-header-footer","--user-data-dir="+Path.Combine(dir.FullName,"profile"),"--print-to-pdf="+pdf,new Uri(source).AbsoluteUri})start.ArgumentList.Add(arg);
            using var process=Process.Start(start)!;
            try{await process.WaitForExitAsync(limit.Token);}finally{if(!process.HasExited)process.Kill(true);}
            var bytes=await File.ReadAllBytesAsync(pdf,limit.Token);
            if(!bytes.AsSpan().StartsWith("%PDF-"u8))throw new IOException();
            return bytes;
        }finally{Slots.Release();try{dir.Delete(true);}catch(IOException){}}
    }
}
