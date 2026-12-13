# Перевірка періоду у звіті 02_VacationUsage: дата початку не пізніша за дату закінчення
$path = Join-Path (Split-Path -Parent $PSScriptRoot) 'HR_Reports\02_VacationUsage.rdl'
[xml]$x = [IO.File]::ReadAllText($path)
$ns = New-Object Xml.XmlNamespaceManager $x.NameTable
$ns.AddNamespace('r', $x.DocumentElement.NamespaceURI)
$bad = 'Parameters!DateFrom.Value > Parameters!DateTo.Value'
$tb = $x.SelectSingleNode("//r:Textbox[@Name='tb24']", $ns)
$v = $tb.SelectSingleNode('.//r:TextRun/r:Value', $ns)
if ($v.InnerText -notmatch 'IIf\(Parameters!DateFrom') {
    $old = $v.InnerText.Substring(1)
    $v.InnerText = "=IIf($bad, ""Помилка: дата початку періоду не може бути пізніше дати закінчення. Змініть параметри."", $old)"
    $tb.SelectSingleNode('.//r:TextRun/r:Style/r:Color', $ns).InnerText = "=IIf($bad, ""#C00000"", ""#4B5563"")"
    foreach ($q in "//r:Chart[@Name='chVacDays']", "//r:Tablix[@Name='tblVacations']") {
        $item = $x.SelectSingleNode($q, $ns)
        $vis = $x.CreateElement('Visibility', $x.DocumentElement.NamespaceURI)
        $h = $x.CreateElement('Hidden', $x.DocumentElement.NamespaceURI)
        $h.InnerText = "=$bad"
        [void]$vis.AppendChild($h); [void]$item.AppendChild($vis)
    }
    $x.Save($path)
}
