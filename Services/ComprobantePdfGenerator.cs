using System.Globalization;
using System.Text;
using AppWeb.Models;
using AppWeb.Validations;

namespace AppWeb.Services
{
    /// <summary>
    /// Generador ligero y autónomo de PDF 1.4 para representación impresa interna de Boleta de Venta y Factura.
    /// No simula aceptación de SUNAT ni genera firmas digitales / CDR ficticios.
    /// </summary>
    public static class ComprobantePdfGenerator
    {
        public static byte[] GenerarPdf(Pago pago, ConfiguracionEmpresa? cfg)
        {
            var comp = pago.Comprobantes?.FirstOrDefault();
            var tipoComp = comp?.tipoComprobante ?? "Boleta";
            bool esFactura = string.Equals(tipoComp, "Factura", StringComparison.OrdinalIgnoreCase);
            var denominacion = esFactura ? "FACTURA" : (string.Equals(tipoComp, "Ticket", StringComparison.OrdinalIgnoreCase) ? "TICKET DE VENTA" : "BOLETA DE VENTA");
            var serieNumero = comp != null ? $"{comp.serie}-{comp.numero}" : $"PAGO-{pago.idPago:D8}";

            var razonEmpresa = !string.IsNullOrWhiteSpace(cfg?.razonSocial) ? cfg.razonSocial : "MKG IMPORTACIONES S.A.C.";
            var rucEmpresa = !string.IsNullOrWhiteSpace(cfg?.ruc) ? cfg.ruc : "-";
            var dirEmpresa = !string.IsNullOrWhiteSpace(cfg?.direccion) ? cfg.direccion : "-";
            var telEmpresa = cfg?.telefono ?? "";
            var moneda = !string.IsNullOrWhiteSpace(cfg?.moneda) ? cfg.moneda : "PEN";
            var simbolo = string.Equals(moneda, "USD", StringComparison.OrdinalIgnoreCase) ? "$" : "S/";
            var igvPct = cfg?.igv ?? 18m;
            var factorIgv = 1m + (igvPct / 100m);

            var cli = pago.venta?.cliente;
            var nombreCliente = !string.IsNullOrWhiteSpace(cli?.razonSocial) ? cli.razonSocial
                : (!string.IsNullOrWhiteSpace(cli?.nombres) ? cli.nombres : "CONSUMIDOR FINAL");
            var docCliente = cli != null && !string.IsNullOrWhiteSpace(cli.numeroDocumento)
                ? $"{cli.tipoDocumento}: {cli.numeroDocumento}"
                : "SIN DOCUMENTO";
            var dirCliente = !string.IsNullOrWhiteSpace(cli?.direccion) ? cli.direccion : "-";

            var detalles = pago.venta?.DetalleVentas?.ToList() ?? [];
            var totalVenta = pago.venta?.total ?? 0m;
            var opGravada = Math.Round(detalles.Any() ? detalles.Sum(d => d.subtotal) : totalVenta, 2);
            var totalDescuentos = Math.Round(detalles.Sum(d => d.descuento), 2);
            var igvMonto = Math.Max(0m, Math.Round(totalVenta - opGravada, 2));
            var vuelto = Math.Max(0m, Math.Round(pago.montoRecibido - totalVenta, 2));
            var montoEnLetras = ValidationHelper.MontoEnLetras(totalVenta, moneda);

            var sb = new StringBuilder();
            // Encabezado visual
            float y = 790f;
            void DrawText(string text, float x, float yPos, int size = 10, bool bold = false)
            {
                var font = bold ? "/F2" : "/F1";
                sb.AppendLine($"BT {font} {size} Tf {x.ToString("0.##", CultureInfo.InvariantCulture)} {yPos.ToString("0.##", CultureInfo.InvariantCulture)} Td ({EscapePdf(text)}) Tj ET");
            }

            void DrawLine(float x1, float y1, float x2, float y2)
            {
                sb.AppendLine($"{x1.ToString("0.##", CultureInfo.InvariantCulture)} {y1.ToString("0.##", CultureInfo.InvariantCulture)} m {x2.ToString("0.##", CultureInfo.InvariantCulture)} {y2.ToString("0.##", CultureInfo.InvariantCulture)} l S");
            }

            // Recuadro derecho RUC / Comprobante
            sb.AppendLine("0.8 w 0.12 0.16 0.34 RG");
            sb.AppendLine("385 735 170 68 re S");
            sb.AppendLine("0 0 0 RG");

            DrawText(Trunc(razonEmpresa.ToUpperInvariant(), 42), 40, y, 13, true);
            DrawText($"RUC: {rucEmpresa}", 40, y - 16, 10, true);
            DrawText($"Direccion: {Trunc(dirEmpresa, 58)}", 40, y - 30, 9);
            if (!string.IsNullOrWhiteSpace(telEmpresa))
                DrawText($"Telefono: {telEmpresa}", 40, y - 43, 9);

            DrawText($"R.U.C. {rucEmpresa}", 415, 785, 10, true);
            DrawText(denominacion, esFactura ? 442 : 412, 767, 11, true);
            DrawText(serieNumero, 418, 749, 11, true);

            y = 712;
            DrawLine(40, y, 555, y);
            y -= 18;

            // Datos del cliente y operación
            DrawText($"Cliente: {Trunc(nombreCliente, 55)}", 40, y, 9, true);
            DrawText($"Fecha Emision: {pago.fechaPago:dd/MM/yyyy}", 385, y, 9);
            y -= 14;
            DrawText($"Documento: {docCliente}", 40, y, 9);
            DrawText($"Hora Emision: {pago.fechaPago:HH:mm:ss}", 385, y, 9);
            y -= 14;
            DrawText($"Direccion: {Trunc(dirCliente, 55)}", 40, y, 9);
            DrawText($"Moneda: {moneda} ({simbolo})", 385, y, 9);
            y -= 14;
            DrawText($"Condicion de Pago: Contado | Metodo: {pago.metodoPago}", 40, y, 9);
            DrawText($"Venta Ref.: #{pago.idVenta}", 385, y, 9);

            y -= 14;
            DrawLine(40, y, 555, y);
            y -= 16;

            // Encabezado de tabla
            if (esFactura)
            {
                DrawText("COD.", 40, y, 8, true);
                DrawText("DESCRIPCION", 95, y, 8, true);
                DrawText("CANT", 265, y, 8, true);
                DrawText("U.M.", 300, y, 8, true);
                DrawText("V.UNIT", 338, y, 8, true);
                DrawText("P.UNIT", 392, y, 8, true);
                DrawText("DESC.", 446, y, 8, true);
                DrawText("IMPORTE", 498, y, 8, true);
            }
            else
            {
                DrawText("COD.", 40, y, 8, true);
                DrawText("DESCRIPCION", 100, y, 8, true);
                DrawText("CANT", 300, y, 8, true);
                DrawText("U.M.", 338, y, 8, true);
                DrawText("P.UNIT", 385, y, 8, true);
                DrawText("DESC.", 440, y, 8, true);
                DrawText("IMPORTE", 495, y, 8, true);
            }

            y -= 6;
            DrawLine(40, y, 555, y);
            y -= 14;

            foreach (var det in detalles)
            {
                if (y < 160) break;
                var cod = Trunc(det.producto?.codigoBarras ?? "-", 10);
                var desc = Trunc(det.producto?.nombre ?? "-", esFactura ? 28 : 34);
                var um = Trunc(det.producto?.unidadMedida?.abreviatura ?? "UNI", 6);
                var valorUnit = det.precioUnitario;
                var precioUnitIncIgv = Math.Round(valorUnit * factorIgv, 2);

                if (esFactura)
                {
                    DrawText(cod, 40, y, 8);
                    DrawText(desc, 95, y, 8);
                    DrawText(det.cantidad.ToString(), 270, y, 8);
                    DrawText(um, 300, y, 8);
                    DrawText(valorUnit.ToString("N2", CultureInfo.InvariantCulture), 338, y, 8);
                    DrawText(precioUnitIncIgv.ToString("N2", CultureInfo.InvariantCulture), 392, y, 8);
                    DrawText(det.descuento.ToString("N2", CultureInfo.InvariantCulture), 446, y, 8);
                    DrawText(det.subtotal.ToString("N2", CultureInfo.InvariantCulture), 498, y, 8);
                }
                else
                {
                    DrawText(cod, 40, y, 8);
                    DrawText(desc, 100, y, 8);
                    DrawText(det.cantidad.ToString(), 305, y, 8);
                    DrawText(um, 338, y, 8);
                    DrawText(valorUnit.ToString("N2", CultureInfo.InvariantCulture), 385, y, 8);
                    DrawText(det.descuento.ToString("N2", CultureInfo.InvariantCulture), 440, y, 8);
                    DrawText(det.subtotal.ToString("N2", CultureInfo.InvariantCulture), 495, y, 8);
                }

                y -= 14;
            }

            DrawLine(40, y, 555, y);
            y -= 18;

            // Importe en letras
            DrawText(Trunc(montoEnLetras, 90), 40, y, 8, true);
            y -= 20;

            // Totales alineados a la derecha
            DrawText($"Op. Gravada:", 370, y, 9);
            DrawText($"{simbolo} {opGravada:N2}", 475, y, 9, true);
            y -= 14;
            if (totalDescuentos > 0m)
            {
                DrawText($"Descuentos:", 370, y, 9);
                DrawText($"{simbolo} {totalDescuentos:N2}", 475, y, 9);
                y -= 14;
            }
            DrawText($"IGV ({igvPct:0.##}%):", 370, y, 9);
            DrawText($"{simbolo} {igvMonto:N2}", 475, y, 9, true);
            y -= 16;
            DrawText("IMPORTE TOTAL:", 370, y, 10, true);
            DrawText($"{simbolo} {totalVenta:N2}", 475, y, 10, true);
            y -= 14;
            DrawText($"Monto Recibido: {simbolo} {pago.montoRecibido:N2}  |  Vuelto: {simbolo} {vuelto:N2}", 40, y, 8);

            // Pie de comprobante y nota transparente sobre emisión electrónica SUNAT
            y -= 26;
            DrawLine(40, y, 555, y);
            y -= 14;
            if (!string.IsNullOrWhiteSpace(cfg?.mensajePie))
            {
                DrawText(Trunc(cfg.mensajePie, 95), 40, y, 8);
                y -= 13;
            }
            DrawText("Representacion impresa interna del sistema. Pendiente de integracion con envio electronico UBL 2.1 / SUNAT.", 40, y, 7);

            return BuildPdfDocument(sb.ToString());
        }

        private static string Trunc(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var limpio = s.Replace("\r", " ").Replace("\n", " ").Trim();
            return limpio.Length <= max ? limpio : limpio[..(max - 1)] + ".";
        }

        private static string EscapePdf(string text)
        {
            // Normaliza caracteres latinos a ASCII/WinAnsi seguro para fuentes Type1 estándar de PDF 1.4
            var normalized = text
                .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U")
                .Replace("á", "a").Replace("é", "e").Replace("í", "i").Replace("ó", "o").Replace("ú", "u")
                .Replace("Ñ", "N").Replace("ñ", "n").Replace("Ü", "U").Replace("ü", "u")
                .Replace("·", "-").Replace("—", "-").Replace("–", "-");

            var sb = new StringBuilder(normalized.Length);
            foreach (char ch in normalized)
            {
                if (ch == '\\' || ch == '(' || ch == ')')
                {
                    sb.Append('\\').Append(ch);
                }
                else if (ch >= 32 && ch <= 126)
                {
                    sb.Append(ch);
                }
                else
                {
                    sb.Append(' ');
                }
            }
            return sb.ToString();
        }

        private static byte[] BuildPdfDocument(string streamContent)
        {
            var streamBytes = Encoding.ASCII.GetBytes(streamContent);
            using var ms = new MemoryStream();
            void WriteStr(string s) => ms.Write(Encoding.ASCII.GetBytes(s));

            var offsets = new List<long>();
            WriteStr("%PDF-1.4\n");

            offsets.Add(ms.Position);
            WriteStr("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

            offsets.Add(ms.Position);
            WriteStr("2 0 obj\n<< /Type /Pages /Kids [3 0 R] /Count 1 >>\nendobj\n");

            offsets.Add(ms.Position);
            WriteStr("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>\nendobj\n");

            offsets.Add(ms.Position);
            WriteStr("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj\n");

            offsets.Add(ms.Position);
            WriteStr("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj\n");

            offsets.Add(ms.Position);
            WriteStr($"6 0 obj\n<< /Length {streamBytes.Length} >>\nstream\n");
            ms.Write(streamBytes);
            WriteStr("\nendstream\nendobj\n");

            long xrefPos = ms.Position;
            WriteStr($"xref\n0 {offsets.Count + 1}\n");
            WriteStr("0000000000 65535 f \n");
            foreach (var off in offsets)
            {
                WriteStr($"{off:0000000000} 00000 n \n");
            }

            WriteStr($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefPos}\n%%EOF");
            return ms.ToArray();
        }
    }
}
