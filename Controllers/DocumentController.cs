using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;

using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;
using System.IO;
using DocumentFormat.OpenXml;
[Route("api/[controller]")]
[ApiController]
public class prodocDocumentController : ControllerBase
{

  private static readonly string BaseDir = AppContext.BaseDirectory;
  private Dictionary<string, string> _productNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

  private static readonly List<TemplateConfig> Templates = new()
{
    new TemplateConfig {
        Id = 1,
        Name = "Packing-List",
        FilePath = Path.Combine(BaseDir, "Templates", "370-Packing-List.docx"),
        Variables = new List<string>{ "CustomerName", "OrderDate", "ContainerNum" }
    },
    new TemplateConfig {
        Id = 2,
        Name = "Commercial-Invoice",
        FilePath = Path.Combine(BaseDir, "Templates", "370-Commercial-invoice.docx"),
        Variables = new List<string>{ "CustomerName", "InvoiceNumber", "InvoiceDate" }
    },
    new TemplateConfig {
        Id = 3,
        Name = "Packing-Declaration",
        FilePath = Path.Combine(BaseDir, "Templates", "363-FCL-Packing-Declaration.docx"),
        Variables = new List<string>{ "CustomerName", "DeliveryDate", "Items" }
    }
};

  private readonly AppDbContext _context;

  public prodocDocumentController(AppDbContext context)
  {
    _context = context;
  }

  // GET: api/Document
  [Authorize]
  [HttpGet]
  public IActionResult GetDocuments([FromQuery] string? range, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
  {
    // 包含导航属性的查询
    var query = _context.Documents
        .Include(p => p.Products) // 包含 Product 导航属性

        .AsQueryable();
    // 处理 filter
    if (!string.IsNullOrEmpty(filter))
    {
      // 反序列化为字典
      // var filterDict = JsonSerializer.Deserialize<Dictionary<string, string>>(filter);

      // if (filterDict != null && filterDict.TryGetValue("productId", out var productId))
      // {
      //   query = query.Where(d => d.ProductId.Contains(productId));
      // }
    }
    // 按照 productId 升序
    query = query.OrderBy(d => d.Id);
    int start = 0, end = 9;
    if (!string.IsNullOrEmpty(range))
    {
      // 解析 range=[start,end]
      var match = System.Text.RegularExpressions.Regex.Match(range, @"\[(\d+),(\d+)\]");
      if (match.Success)
      {
        start = int.Parse(match.Groups[1].Value);
        end = int.Parse(match.Groups[2].Value);
      }
    }
    int count = end - start + 1;
    var totalCount = query.Count();
    var documents = query.Skip(start).Take(count).ToList();

    Response.Headers.Append("Content-Range", $"documents {start}-{start + documents.Count - 1}/{totalCount}");
    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(documents);
  }


  [Authorize]
  [HttpPost("batchDelete")]
  public async Task<IActionResult> BatchDelete([FromBody] List<int> ids)
  {
    if (ids == null || !ids.Any())
    {
      return BadRequest("未提供任何要删除的document ID。");
    }

    // 查询所有匹配的订单
    var documents = await _context.Documents
        .Where(s => ids.Contains(s.Id))
        .ToListAsync();

    if (!documents.Any())
    {
      return NotFound("未找到任何匹配的Document。");
    }

    _context.Documents.RemoveRange(documents);

    try
    {
      await _context.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
      // 外键约束导致删除失败
      return Conflict(new { message = "部分document已被其他数据引用，无法删除。" });
    }

    return NoContent();
  }

  // GET: api/Document/5
  [HttpGet("{id}")]
  public async Task<ActionResult<Document>> GetDocument(int id)
  {
    var document = await _context.Documents
        .Include(d => d.Products)!


        .FirstOrDefaultAsync(d => d.Id == id);

    if (document == null)
      return NotFound();

    return Ok(document);
  }

  // POST: api/Document
  [HttpPost("generate")]
  public async Task<IActionResult> generate(Document model)
  {
    if (model.Id > 0)
    {
      var id = model.Id;
      var existing = await _context.Documents
          .Include(d => d.Products)
          .FirstOrDefaultAsync(d => d.Id == model.Id);
      if (id != model.Id)
        return BadRequest();
      if (existing == null)
        return NotFound();

      // 更新需要的标量字段（按需调整字段列表）
      existing.ContainerNumber = model.ContainerNumber;
      existing.SealNumber = model.SealNumber;
      existing.CustomerName = model.CustomerName;
      existing.FormDate = model.FormDate;
      existing.Building = model.Building;
      existing.Road = model.Road;
      existing.City = model.City;
      existing.Country = model.Country;
      existing.Email = model.Email;
      existing.Phone = model.Phone;
      existing.Fax = model.Fax;
      existing.Attn = model.Attn;
      existing.ExporterInvoiceNumber = model.ExporterInvoiceNumber;
      existing.PortOfLoading = model.PortOfLoading;
      existing.PortOfDischarge = model.PortOfDischarge;
      existing.FinalDestination = model.FinalDestination;
      existing.BuyerOrderNumber = model.BuyerOrderNumber;
      existing.ContractNumber = model.ContractNumber;
      existing.FlightVoyageNumber = model.FlightVoyageNumber;
      existing.VesselName = model.VesselName;
      existing.VesselVoyageNo = model.VesselVoyageNo;
      existing.Incoterm = model.Incoterm;
      existing.IncotermPlace = model.IncotermPlace;
      existing.ETA = model.ETA;
      existing.ETD = model.ETD;
      existing.TemplateIds = model.TemplateIds;
      existing.TotalNetAmount = model.TotalNetAmount;
      existing.TotalToPay = model.TotalToPay;
      existing.TotalCarton = model.TotalCarton;
      existing.TotalNetWeight = model.TotalNetWeight;

      existing.TotalGrossWeight = model.TotalGrossWeight;
      existing.TotalCube = model.TotalCube;
      existing.PrinterName = model.PrinterName;
      existing.NumberLink = model.NumberLink;
      // existing.CreatedDate 保持不变（按需处理）

      // 先清空原有子表（Products）
      if (existing.Products != null && existing.Products.Any())
      {
        _context.DocumentProducts.RemoveRange(existing.Products);
      }

      // 再新增客户端传入的子表
      if (model.Products != null && model.Products.Any())
      {
        foreach (var p in model.Products)
        {
          var newProd = new DocumentProduct
          {
            ProductId = p.ProductId,
            BatchNumber = p.BatchNumber,
            CartonQuantity = p.CartonQuantity,
            GrossWeight = p.GrossWeight,
            NetWeight = p.NetWeight,
            DocumentId = id,
            Cube = p.Cube,
            UnitQuantity = p.UnitQuantity,
            UnitPrice = p.UnitPrice,
            CartonPrice = p.CartonPrice,
            NetAmount = p.NetAmount,
            AmountToPay = p.AmountToPay,
            ManufactureDate = p.ManufactureDate,
            ExpiryDate = p.ExpiryDate

          };
          _context.DocumentProducts.Add(newProd);
        }
      }

      await _context.SaveChangesAsync();
      return GenerateDocx(existing);
    }
    else
    {
      // 1. 创建父表 Document
      var document = new Document
      {
        ContainerNumber = model.ContainerNumber,
        SealNumber = model.SealNumber,
        CustomerName = model.CustomerName,
        FormDate = model.FormDate,
        Building = model.Building,
        Road = model.Road,
        City = model.City,
        Country = model.Country,
        Email = model.Email,
        Phone = model.Phone,
        Fax = model.Fax,
        Attn = model.Attn,
        ExporterInvoiceNumber = model.ExporterInvoiceNumber,
        PortOfLoading = model.PortOfLoading,
        PortOfDischarge = model.PortOfDischarge,
        FinalDestination = model.FinalDestination,
        BuyerOrderNumber = model.BuyerOrderNumber,
        ContractNumber = model.ContractNumber,
        FlightVoyageNumber = model.FlightVoyageNumber,
        VesselName = model.VesselName,
        VesselVoyageNo = model.VesselVoyageNo,
        Incoterm = model.Incoterm,
        IncotermPlace = model.IncotermPlace,
        ETA = model.ETA,
        ETD = model.ETD,
        TemplateIds = model.TemplateIds,
        CreatedDate = DateTime.UtcNow,
        TotalNetAmount = model.TotalNetAmount,
        TotalToPay = model.TotalToPay,
        TotalCarton = model.TotalCarton,
        TotalNetWeight = model.TotalNetWeight,
        TotalGrossWeight = model.TotalGrossWeight,
        TotalCube = model.TotalCube,
        PrinterName = model.PrinterName,
        NumberLink = model.NumberLink,
        Products = new List<DocumentProduct>() // 先空列表
      };

      // 先保存父表，生成 Id
      _context.Documents.Add(document);
      await _context.SaveChangesAsync();

      // 2. 插入子表 DocumentProduct，并设置 DocumentId
      if (model.Products != null && model.Products.Any())
      {
        foreach (var p in model.Products)
        {
          var product = new DocumentProduct
          {
            ProductId = p.ProductId,
            BatchNumber = p.BatchNumber,
            CartonQuantity = p.CartonQuantity,
            GrossWeight = p.GrossWeight,
            NetWeight = p.NetWeight,
            DocumentId = document.Id, // 外键
            Cube = p.Cube,
            UnitQuantity = p.UnitQuantity,
            UnitPrice = p.UnitPrice,
            CartonPrice = p.CartonPrice,
            NetAmount = p.NetAmount,
            AmountToPay = p.AmountToPay,
            ManufactureDate = p.ManufactureDate,
            ExpiryDate = p.ExpiryDate

          };
          _context.DocumentProducts.Add(product);
        }

        await _context.SaveChangesAsync();

      }
      // 用这些数据生成document
      return GenerateDocx(document);
    }
  }

  public IActionResult GenerateDocx(Document document)
  {
    // 从 Materials 表读取（若存在）
    try
    {
      var materials = _context.Set<Material>().AsNoTracking().ToList();
      foreach (var m in materials)
      {
        var key = GetPropValue(m, "ProductId");
        var name = GetPropValue(m, "Name");
        if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(name) && !_productNameMap.ContainsKey(key))
          _productNameMap[key] = name;
      }
    }
    catch { /* 忽略不存在的实体或查询错误 */ }
    try
    {
      if (document.TemplateIds == null || !document.TemplateIds.Any())
        return BadRequest("该文档没有关联任何模板");

      // 如果只有一个模板，返回单个文件
      if (document.TemplateIds.Length == 1)
      {
        var template = Templates.FirstOrDefault(t => t.Id == document.TemplateIds.First());
        if (template == null)
          return BadRequest("模板不存在");

        return GenerateSingleDocx(document, template);
      }

      // 如果有多个模板，创建ZIP文件包含所有生成的文档
      return GenerateMultipleDocx(document, document.TemplateIds.ToList());
    }
    catch (Exception ex)
    {
      return StatusCode(500, $"生成文档时发生错误: {ex.Message}");
    }
  }

  private IActionResult GenerateSingleDocx(Document document, TemplateConfig template)
  {
    try
    {
      if (!System.IO.File.Exists(template.FilePath))
        return NotFound("模板文件未找到: " + template.FilePath);

      var fileName = $"{template.Name}-{document.DocumentNumber}-{DateTime.Now:yyyyMMdd-HHmmss}.docx";
      var outputPath = Path.Combine("wwwroot/generated", fileName);

      // 生成单个文档
      var generatedFile = ProcessTemplate(template, document, outputPath);

      if (generatedFile == null)
        return StatusCode(500, "文档生成失败");

      var fileBytes = System.IO.File.ReadAllBytes(generatedFile);

      // 清理临时文件
      try { System.IO.File.Delete(generatedFile); } catch { }

      return File(fileBytes,
          "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
          fileName);
    }
    catch (Exception ex)
    {
      return StatusCode(500, $"生成单个文档时发生错误: {ex.Message}");
    }
  }

  private IActionResult GenerateMultipleDocx(Document document, List<int> templateIds)
  {
    var generatedFilesBag = new System.Collections.Concurrent.ConcurrentBag<string>();

    try
    {
      // 并行提交每个模板的生成任务，保证每个模板在独立的临时文件/最终文件上处理，不互相影响
      var tasks = new List<Task>();
      foreach (var templateId in templateIds)
      {
        var template = Templates.FirstOrDefault(t => t.Id == templateId);
        if (template == null || !System.IO.File.Exists(template.FilePath))
          continue;

        // 保证输出文件名对每个模板唯一（包含毫秒和模板 Id）
        var fileName = $"{template.Name}-{document.DocumentNumber}-{DateTime.Now:yyyyMMdd-HHmmssfff}-{template.Id}.docx";
        var outputPath = Path.Combine("wwwroot/generated", fileName);

        tasks.Add(Task.Run(() =>
        {
          try
          {
            var generatedFile = ProcessTemplate(template, document, outputPath);
            if (!string.IsNullOrEmpty(generatedFile))
              generatedFilesBag.Add(generatedFile);
          }
          catch (Exception ex)
          {
            Console.WriteLine($"模板 {template?.Name} 生成失败: {ex.Message}");
          }
        }));
      }

      Task.WaitAll(tasks.ToArray());

      var generatedFiles = generatedFilesBag.ToList();
      if (!generatedFiles.Any())
        return StatusCode(500, "没有成功生成任何文档");

      // 如果只生成了一个文档，直接返回该文档
      if (generatedFiles.Count == 1)
      {
        var singleFile = generatedFiles[0];
        var fileBytes = System.IO.File.ReadAllBytes(singleFile);
        var fileName = Path.GetFileName(singleFile);

        // 清理临时文件
        try { System.IO.File.Delete(singleFile); } catch { }

        return File(fileBytes,
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            fileName);
      }

      // 创建ZIP文件
      var zipFileName = $"Documents-{document.DocumentNumber}-{DateTime.Now:yyyyMMdd-HHmmss}.zip";
      var zipPath = Path.Combine("wwwroot/generated", zipFileName);

      using (var zip = new System.IO.Compression.ZipArchive(
          System.IO.File.Create(zipPath),
          System.IO.Compression.ZipArchiveMode.Create))
      {
        foreach (var file in generatedFiles)
        {
          var entryName = Path.GetFileName(file);
          var entry = zip.CreateEntry(entryName);

          using (var entryStream = entry.Open())
          using (var fileStream = System.IO.File.OpenRead(file))
          {
            fileStream.CopyTo(entryStream);
          }
        }
      }

      // 清理临时文件
      foreach (var file in generatedFiles)
      {
        try { System.IO.File.Delete(file); } catch { }
      }

      var zipBytes = System.IO.File.ReadAllBytes(zipPath);

      // 清理ZIP文件
      try { System.IO.File.Delete(zipPath); } catch { }

      Response.Headers["Content-Disposition"] =
    $"attachment; filename=\"{zipFileName}\""; // 只保留 filename
      Response.Headers.Remove("Content-Type"); // 可选：移除默认类型（防止重复）
      Response.Headers["Content-Type"] = "application/zip";

      return new FileContentResult(zipBytes, "application/zip");

    }
    catch (AggregateException aggEx)
    {
      foreach (var ex in aggEx.InnerExceptions) Console.WriteLine(ex.Message);
      foreach (var file in generatedFilesBag) try { System.IO.File.Delete(file); } catch { }
      return StatusCode(500, "并行生成文档时发生错误");
    }
    catch (Exception ex)
    {
      foreach (var file in generatedFilesBag) try { System.IO.File.Delete(file); } catch { }
      return StatusCode(500, $"生成多个文档时发生错误: {ex.Message}");
    }
  }


  private string? GetPropValue(object obj, string propName)
  {
    try
    {
      var pi = obj.GetType().GetProperty(propName);
      if (pi == null) return null;
      var v = pi.GetValue(obj);
      return v?.ToString();
    }
    catch { return null; }
  }
  private string? ProcessTemplate(TemplateConfig template, Document document, string outputPath)
  {


    string? tempFile = null;
    try
    {
      Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

      // 模板必须存在
      if (!System.IO.File.Exists(template.FilePath))
      {
        Console.WriteLine($"模板文件未找到: {template.FilePath}");
        return null;
      }

      // 目标基础名与可能的唯一后缀准备
      string finalPath = outputPath;
      if (System.IO.File.Exists(finalPath) && IsFileLocked(finalPath))
      {
        finalPath = Path.Combine(Path.GetDirectoryName(outputPath)!,
          Path.GetFileNameWithoutExtension(outputPath) + "-" + Guid.NewGuid().ToString("N") + Path.GetExtension(outputPath));
      }

      // 1) 复制到临时文件，避免直接在目标上与其他进程竞争
      tempFile = Path.Combine(Path.GetTempPath(), Path.GetFileNameWithoutExtension(outputPath) + "-" + Guid.NewGuid().ToString("N") + Path.GetExtension(outputPath));
      System.IO.File.Copy(template.FilePath, tempFile, true);

      // 2) 在临时文件上打开并修改
      using (var fs = System.IO.File.Open(tempFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
      using (var wordDoc = WordprocessingDocument.Open(fs, true))
      {
        var mainPart = wordDoc.MainDocumentPart!;
        var body = mainPart.Document.Body!;
        var replacements = new Dictionary<string, string>();

        // 基本属性
        foreach (var prop in document.GetType().GetProperties())
        {
          if (prop.PropertyType == typeof(int[]) || prop.PropertyType.IsGenericType)
            continue;
          var value = prop.GetValue(document)?.ToString() ?? "";
          replacements[prop.Name] = value;
        }

        // 产品信息
        if (document.Products?.Any() == true)
        {

          // 更稳健地找到包含 {{ProductRows}} 的模板行（处理占位符被拆 Run / 在段落中的情况）
          // ---- 处理 ProductRows ----
          if (document.Products?.Any() == true)
          {
            // replacements["TotalQuantity"] = document.Products.Sum(p => p.CartonQuantity).ToString();
            // replacements["TotalGrossWeight"] = document.Products.Sum(p => p.GrossWeight).ToString("F2");
            // replacements["TotalNetWeight"] = document.Products.Sum(p => p.NetWeight).ToString("F2");
            // replacements["ProductCount"] = document.Products.Count.ToString();

            // 找到占位符行（支持跨Run匹配）
            TableRow? templateRow = null;
            foreach (var para in body.Descendants<Paragraph>())
            {
              var text = string.Concat(para.Descendants<Text>().Select(t => t.Text));
              if (text.Contains("{{ProductRows}}", StringComparison.OrdinalIgnoreCase))
              {
                templateRow = para.Ancestors<TableRow>().FirstOrDefault();
                if (templateRow != null) break;
              }
            }

            if (templateRow != null)
            {
              var table = templateRow.Ancestors<Table>().FirstOrDefault();
              if (table != null)
              {
                var lastInsertedRow = templateRow;
                foreach (var p in document.Products)
                {
                  // var productTitle = !string.IsNullOrEmpty(p.ProductId) ? p.ProductId : "Product";
                  var productTitle = (!string.IsNullOrEmpty(p.ProductId) && _productNameMap != null && _productNameMap.TryGetValue(p.ProductId, out var nm))
                                   ? nm
                                  : (p.ProductId ?? "Product");
                  var batchNo = !string.IsNullOrEmpty(p.BatchNumber) ? p.BatchNumber : "";

                  TableRow newRow;

                  if (template.Name?.Contains("Commercial", StringComparison.OrdinalIgnoreCase) == true)
                  {
                    newRow = new TableRow(
                        new TableCell(
                            new Paragraph(CreateRun($"{productTitle}")),
                new Paragraph(CreateRun($"Batch No: {batchNo}"))
                        ),
                        CreateTextCell(p.CartonQuantity.ToString()),
                        CreateTextCell(p.UnitQuantity.ToString()),
                        CreateTextCell(p.NetWeight.ToString("N2")),
                        CreateTextCell(p.GrossWeight.ToString("N2")),
                        CreateTextCell(p.UnitPrice.ToString("N2")),
                        CreateTextCell(p.CartonPrice.ToString("N2")),
                        CreateTextCell(p.NetAmount.ToString("N2")),
                        CreateTextCell(p.AmountToPay.ToString("N2"))
                    );
                  }
                  else
                  {
                    var enCulture2 = new CultureInfo("en-US");

                    var manufactureDate = p.ManufactureDate.ToString("dd/MM/yyyy", enCulture2);
                    var expiryDate = p.ExpiryDate.ToString("dd/MM/yyyy", enCulture2);
                    newRow = new TableRow(
                        new TableCell(
                            new Paragraph(CreateRun($"{productTitle} Batch No: {p.BatchNumber}")),
                            new Paragraph(CreateRun($"Date of Manufacture: {manufactureDate}")),
                            new Paragraph(CreateRun($"Date of Expiry: {expiryDate}"))
                        ),
                        CreateTextCell(p.CartonQuantity.ToString()),
                        CreateTextCell(p.UnitQuantity.ToString()),
                        CreateTextCell(p.NetWeight.ToString("N2")),
                        CreateTextCell(p.GrossWeight.ToString("N2")),
                        CreateTextCell(p.Cube.ToString("N2"))
                    );
                  }

                  // 在插入行之前
                  var tblProps = table.GetFirstChild<TableProperties>() ?? table.PrependChild(new TableProperties());
                  tblProps.TableLayout = new TableLayout() { Type = TableLayoutValues.Autofit };
                  tblProps.TableWidth = new TableWidth() { Type = TableWidthUnitValues.Auto, Width = "0" };
                  table.InsertAfter(newRow, lastInsertedRow);
                  lastInsertedRow = newRow;
                }

                // 删除模板行
                templateRow.Remove();
              }
            }

            // 最后清理残留 {{ProductRows}}
            ReplacePlaceholderAcrossRuns(body, "{{ProductRows}}", "");
          }


          // 日期字段格式化
          var enCulture = new CultureInfo("en-US");
          replacements["FormDate"] = document.FormDate.ToString("dd-MMM-yyyy", enCulture);
          replacements["ETD"] = document.ETD.ToString("dd-MMM-yyyy", enCulture);
          replacements["ETA"] = document.ETA.ToString("dd-MMM-yyyy", enCulture);
          replacements["CreatedDateFormatted"] = document.CreatedDate.ToString("dd-MMM-yyyy", enCulture);

          replacements["TotalNetWeight"] = document.TotalNetWeight.ToString("N2");
          replacements["TotalGrossWeight"] = document.TotalGrossWeight.ToString("N2");
          replacements["TotalCube"] = document.TotalCube.ToString("N2");
          replacements["TotalNetAmount"] = document.TotalNetAmount.ToString("N2");
          replacements["TotalToPay"] = document.TotalToPay.ToString("N2");
          // 在 OpenXML 层替换文本
          // 使用跨 Run 替换，逐个占位符替换整个 body（支持 {{Key}} 与 {Key} 两种写法）
          foreach (var kv in replacements)
          {
            if (kv.Key == null) continue;
            ReplacePlaceholderAcrossRuns(body, $"{{{{{kv.Key}}}}}", kv.Value);
            ReplacePlaceholderAcrossRuns(body, $"{{{kv.Key}}}", kv.Value);
          }

          mainPart.Document.Save();
        } // using -> 确保临时文件上的句柄已释放

        // 3) 将临时文件原子移动到最终路径（带重试和唯一名回退）
        const int moveMaxAttempts = 5;
        int moveAttempt = 0;
        while (true)
        {
          try
          {
            // 若目标存在且未被锁，先删除以便替换；若被锁则改用唯一名回退
            if (System.IO.File.Exists(finalPath))
            {
              if (IsFileLocked(finalPath))
              {
                finalPath = Path.Combine(Path.GetDirectoryName(outputPath)!,
                  Path.GetFileNameWithoutExtension(outputPath) + "-" + Guid.NewGuid().ToString("N") + Path.GetExtension(outputPath));
              }
              else
              {
                System.IO.File.Delete(finalPath);
              }
            }

            System.IO.File.Move(tempFile, finalPath);
            tempFile = null; // 已移动，防止后续删除
            break;
          }
          catch (IOException) when (++moveAttempt < moveMaxAttempts)
          {
            Thread.Sleep(200);
            if (moveAttempt == moveMaxAttempts - 1)
            {
              finalPath = Path.Combine(Path.GetDirectoryName(outputPath)!,
                Path.GetFileNameWithoutExtension(outputPath) + "-" + Guid.NewGuid().ToString("N") + Path.GetExtension(outputPath));
            }
          }
        }

        return finalPath;
      }
    }
    catch (Exception ex)
    {
      Console.WriteLine($"处理模板时发生错误: {ex.Message}");
      // 清理临时文件
      try { if (tempFile != null && System.IO.File.Exists(tempFile)) System.IO.File.Delete(tempFile); } catch { }
      return null;
    }
  }


  private static Run CreateRun(string text)
  {
    return new Run(
        new RunProperties(
            new RunFonts { Ascii = "Arial", HighAnsi = "Arial", EastAsia = "Arial" },
            new FontSize { Val = "18" }
        ),
        new Text(text) { Space = SpaceProcessingModeValues.Preserve }
    );
  }
  private void ReplacePlaceholderAcrossRuns(OpenXmlElement container, string placeholder, string replacement)
  {
    if (string.IsNullOrEmpty(placeholder)) return;

    // 对 container 内所有段落进行处理
    foreach (var paragraph in container.Descendants<Paragraph>())
    {
      var textNodes = paragraph.Descendants<Text>().ToList();
      if (!textNodes.Any()) continue;

      // 构建段落完整文本及每个 Text 的起始索引
      var sb = new System.Text.StringBuilder();
      var startIndices = new List<int>(textNodes.Count);
      foreach (var t in textNodes)
      {
        startIndices.Add(sb.Length);
        sb.Append(t.Text ?? "");
      }

      var full = sb.ToString();
      int foundAt = full.IndexOf(placeholder, StringComparison.OrdinalIgnoreCase);
      while (foundAt >= 0)
      {
        int startNode = -1, endNode = -1, startOffset = 0, endOffset = 0;
        for (int i = 0; i < textNodes.Count; i++)
        {
          int nodeStart = startIndices[i];
          int nodeEnd = nodeStart + (textNodes[i].Text?.Length ?? 0);
          if (startNode == -1 && foundAt >= nodeStart && foundAt < nodeEnd)
          {
            startNode = i;
            startOffset = foundAt - nodeStart;
          }
          if (startNode != -1 && (foundAt + placeholder.Length) > nodeStart && (foundAt + placeholder.Length) <= nodeEnd)
          {
            endNode = i;
            endOffset = (foundAt + placeholder.Length) - nodeStart;
            break;
          }
        }

        if (startNode == -1 || endNode == -1) break;

        var startText = textNodes[startNode];
        var endText = textNodes[endNode];

        var prefix = (startText.Text ?? "").Substring(0, startOffset);
        var suffix = (endText.Text ?? "").Substring(endOffset);

        // 写回替换后的文本到 startText，保留 Run/RunProperties 不变
        startText.Text = prefix + replacement + suffix;

        // 清空中间被占用的 Text 节点内容
        for (int k = startNode + 1; k <= endNode; k++)
        {
          textNodes[k].Text = string.Empty;
        }

        // 重新构建搜索字符串以处理同一段落内的多个占位
        sb.Clear();
        startIndices.Clear();
        foreach (var t in textNodes)
        {
          startIndices.Add(sb.Length);
          sb.Append(t.Text);
        }
        full = sb.ToString();
        foundAt = full.IndexOf(placeholder, StringComparison.OrdinalIgnoreCase);
      }
    }
  }

  // 新增：检测文件是否被占用
  private bool IsFileLocked(string filePath)
  {
    try
    {
      using (var stream = System.IO.File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
      {
        // 可打开说明未被锁
      }
      return false;
    }
    catch (IOException)
    {
      return true;
    }
  }


  // 辅助函数：快速生成单元格
  private TableCell CreateTextCell(string text)
  {
    var rp = new RunProperties(
        new RunFonts { Ascii = "Arial", HighAnsi = "Arial", EastAsia = "Arial" },
        new FontSize { Val = "18" } // 24 = 12pt
    );
    var run = new Run(rp, new Text(text) { Space = SpaceProcessingModeValues.Preserve });
    return new TableCell(new Paragraph(run));
  }


  [HttpPut("{id}")]
  public async Task<IActionResult> UpdateDocument(int id, Document document)
  {
    if (id != document.Id)
      return BadRequest();

    // 先从数据库加载原有实体（包含 Products），避免 change-tracker 把旧子项“合并”到传入实体
    var existing = await _context.Documents
        .Include(d => d.Products)
        .FirstOrDefaultAsync(d => d.Id == id);

    if (existing == null)
      return NotFound();

    // 更新需要的标量字段（按需调整字段列表）
    existing.ContainerNumber = document.ContainerNumber;
    existing.SealNumber = document.SealNumber;
    existing.CustomerName = document.CustomerName;
    existing.FormDate = document.FormDate;
    existing.Building = document.Building;
    existing.Road = document.Road;
    existing.City = document.City;
    existing.Country = document.Country;
    existing.Email = document.Email;
    existing.Phone = document.Phone;
    existing.Fax = document.Fax;
    existing.Attn = document.Attn;
    existing.ExporterInvoiceNumber = document.ExporterInvoiceNumber;
    existing.PortOfLoading = document.PortOfLoading;
    existing.PortOfDischarge = document.PortOfDischarge;
    existing.FinalDestination = document.FinalDestination;
    existing.BuyerOrderNumber = document.BuyerOrderNumber;
    existing.ContractNumber = document.ContractNumber;
    existing.FlightVoyageNumber = document.FlightVoyageNumber;
    existing.Incoterm = document.Incoterm;
    existing.IncotermPlace = document.IncotermPlace;
    existing.ETA = document.ETA;
    existing.ETD = document.ETD;
    existing.TemplateIds = document.TemplateIds;
    // existing.CreatedDate 保持不变（按需处理）

    // 先清空原有子表（Products）
    if (existing.Products != null && existing.Products.Any())
    {
      _context.DocumentProducts.RemoveRange(existing.Products);
    }

    // 再新增客户端传入的子表
    if (document.Products != null && document.Products.Any())
    {
      foreach (var p in document.Products)
      {
        var newProd = new DocumentProduct
        {
          ProductId = p.ProductId,
          BatchNumber = p.BatchNumber,
          CartonQuantity = p.CartonQuantity,
          GrossWeight = p.GrossWeight,
          NetWeight = p.NetWeight,
          DocumentId = id
        };
        _context.DocumentProducts.Add(newProd);
      }
    }

    await _context.SaveChangesAsync();

    //generate document after update
    return GenerateDocx(existing);
    // return NoContent();
  }


  // DELETE: api/Document/5
  [HttpDelete("{id}")]
  public async Task<IActionResult> DeleteDocument(int id)
  {
    var document = await _context.Documents
        .Include(d => d.Products)

        .FirstOrDefaultAsync(d => d.Id == id);

    if (document == null)
      return NotFound();

    _context.DocumentProducts.RemoveRange(document.Products!);

    _context.Documents.Remove(document);
    await _context.SaveChangesAsync();

    return NoContent();
  }
}