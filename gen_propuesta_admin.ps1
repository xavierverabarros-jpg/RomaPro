# Genera la propuesta de modulos administrativos reutilizando la plantilla original
$ErrorActionPreference = 'Stop'

$origen = 'C:\Verax\Personales\B&S\propuesta_insumo\Propuesta_Versoftec_B&S_Logistics.docx'
$dest   = 'C:\Verax\Personales\B&S\propuesta_insumo\Propuesta_Versoftec_B&S_Modulos_Administrativos.docx'

Copy-Item -LiteralPath $origen -Destination $dest -Force

$word = New-Object -ComObject Word.Application
$word.Visible = $false
$word.DisplayAlerts = 0
try { $word.AutomationSecurity = 3 } catch {}

$doc = $word.Documents.Open($dest)

# Limpiar contenido del cuerpo (conserva encabezados, pies y estilos)
$doc.Content.Delete()

$sel = $word.Selection

# Constantes Word
$wdStory = 6; $wdPageBreak = 7
$stNormal = -1; $stH1 = -2; $stH2 = -3; $stH3 = -4
$hdrColor = 7949855   # RGB(31,78,121) azul corporativo
$hdrFontColor = 16777215  # blanco

# Colores de barras Gantt (formato BGR de Word: R+G*256+B*65536)
$colorNucleo        = 0x8B9BA5  # gris azulado
$colorAsociados     = 0x7A8A0D  # verde azulado
$colorTalento       = 0xC46925  # azul
$colorCompras       = 0x125AA0  # naranja/marrón
$colorInventarios   = 0x1D7047  # verde oliva
$colorMantenimiento = 0xB54B8A  # violeta
$colorNotificaciones= 0x6E48B5  # rosa/magenta
$colorOficios       = 0xA37F2F  # azul acero
$colorCierre        = 0x2B5A8A  # marrón

function Para {
  param([string]$Text, [int]$Style = -1, [switch]$Bold, [double]$Size = 0, [int]$Align = 0, [double]$Indent = 0)
  $sel.EndKey($wdStory) | Out-Null
  $sel.Style = $Style
  $sel.ParagraphFormat.Alignment = $Align
  if ($Size -gt 0) { $sel.Font.Size = $Size }
  if ($Bold) { $sel.Font.Bold = 1 } else { $sel.Font.Bold = 0 }
  if ($Indent -gt 0) { $sel.ParagraphFormat.LeftIndent = $Indent }
  $sel.TypeText($Text)
  $sel.TypeParagraph()
  if ($Indent -gt 0) { $sel.ParagraphFormat.LeftIndent = 0 }
  $sel.Font.Bold = 0
}

function Bullet {
  param([string]$Text)
  Para -Text ('•  ' + $Text) -Indent 14
}

function T {
  param([string[]]$Headers, [object[][]]$Rows)
  $sel.EndKey($wdStory) | Out-Null
  $n = $Rows.Count + 1
  $tbl = $doc.Tables.Add($sel.Range, $n, $Headers.Count)
  $tbl.Borders.Enable = 1
  $tbl.Range.Font.Size = 10
  for ($c = 1; $c -le $Headers.Count; $c++) {
    $cell = $tbl.Cell(1, $c)
    $cell.Range.Text = $Headers[$c-1]
    $cell.Range.Font.Bold = 1
    $cell.Range.Font.Color = $hdrFontColor
    $cell.Shading.BackgroundPatternColor = $hdrColor
  }
  for ($r = 0; $r -lt $Rows.Count; $r++) {
    for ($c = 1; $c -le $Headers.Count; $c++) {
      $tbl.Cell($r + 2, $c).Range.Text = [string]$Rows[$r][$c-1]
    }
  }
  $tbl.AutoFitBehavior(2)
  $tbl.Range.Font.Size = 10
}

function GanttTable {
  # Gantt visual: filas = modulos, columnas = meses, celdas sombreadas cuando el modulo esta activo
  param([object[][]]$Rows)  # cada fila: @(Nombre, colorBGR, semanaInicio, semanaFin)
  $start = Get-Date '2026-12-01'
  $totalWeeks = ($Rows | ForEach-Object { $_[3] } | Measure-Object -Maximum).Maximum
  $totalDays = $totalWeeks * 7
  $end = $start.AddDays($totalDays - 1)
  $months = @()
  $cur = Get-Date -Year $start.Year -Month $start.Month -Day 1
  while ($cur -le $end) { $months += $cur; $cur = $cur.AddMonths(1) }
  $nCols = $months.Count + 1

  $sel.EndKey($wdStory) | Out-Null
  $tbl = $doc.Tables.Add($sel.Range, $Rows.Count + 1, $nCols)
  $tbl.Borders.Enable = 1
  $tbl.Range.Font.Size = 9
  $tbl.Cell(1,1).Range.Text = 'Módulo'
  $tbl.Cell(1,1).Range.Font.Bold = 1
  $tbl.Cell(1,1).Range.Font.Color = $hdrFontColor
  $tbl.Cell(1,1).Shading.BackgroundPatternColor = $hdrColor
  for ($m = 0; $m -lt $months.Count; $m++) {
    $c = $tbl.Cell(1, $m + 2)
    $c.Range.Text = $months[$m].ToString('MMM yy', [System.Globalization.CultureInfo]::GetCultureInfo('es-EC'))
    $c.Range.Font.Bold = 1
    $c.Range.Font.Color = $hdrFontColor
    $c.Shading.BackgroundPatternColor = $hdrColor
  }
  for ($r = 0; $r -lt $Rows.Count; $r++) {
    $name, $rgb, $w1, $w2 = $Rows[$r]
    $tbl.Cell($r + 2, 1).Range.Text = $name
    $tbl.Cell($r + 2, 1).Range.Font.Bold = 1
    $barStart = $start.AddDays(($w1 - 1) * 7)
    $barEnd = $start.AddDays($w2 * 7 - 1)
    for ($m = 0; $m -lt $months.Count; $m++) {
      $moStart = $months[$m]
      $moEnd = $moStart.AddMonths(1).AddDays(-1)
      $cell = $tbl.Cell($r + 2, $m + 2)
      if ($barStart -le $moEnd -and $barEnd -ge $moStart) {
        $cell.Shading.BackgroundPatternColor = $rgb
      } else {
        $cell.Shading.BackgroundPatternColor = 16777215
      }
    }
  }
  $tbl.AutoFitBehavior(1)
}

# ============================================================
# PORTADA
# ============================================================
Para -Text 'VERSOFTEC' -Align 1 -Size 28 -Bold
Para -Text 'Versatile Software Technologies — Ingeniería de Software a Medida' -Align 1 -Size 11
Para -Text ''
Para -Text 'PROPUESTA TÉCNICA' -Align 1 -Size 20 -Bold
Para -Text 'Cronograma de Desarrollo — Módulos Administrativos' -Align 1 -Size 14 -Bold
Para -Text 'Plataforma Empresarial Modular B&S Logistics' -Align 1 -Size 12
Para -Text ''
Para -Text 'Documento: PROP-VSF-2026-012' -Align 1 -Size 11
Para -Text 'Fecha: 17 de noviembre de 2026' -Align 1 -Size 11
Para -Text 'Versión: 1.0 — Confidencial' -Align 1 -Size 11
Para -Text 'Validez de la oferta: 30 días calendario' -Align 1 -Size 11
Para -Text 'Dirigido a: B&S Logistics' -Align 1 -Size 11
Para -Text 'Asunto: Desarrollo de los módulos administrativos — Talento Humano, Compras, Gestión de Asociados de Negocio, Inventarios, Mantenimiento, Notificaciones y Control de Oficios' -Align 1 -Size 11
Para -Text ''
Para -Text 'Director de Proyectos: Ing. Xavier Vera Barros' -Align 1 -Size 11
$sel.EndKey($wdStory) | Out-Null
$sel.InsertBreak($wdPageBreak)

# ============================================================
# 1. CONTEXTO Y OBJETIVO
# ============================================================
Para -Text '1. Contexto y Objetivo' -Style $stH1
Para -Text 'Sobre la base del módulo operativo actualmente en producción, Versoftec plantea extender la plataforma con los siete módulos administrativos que complementan el ciclo completo de gestión de B&S Logistics. Con esta extensión, la operación diaria (importaciones, logística y comercial) queda integrada con la gestión interna del negocio: el personal, las compras, los proveedores y asociados, los inventarios, los activos, las comunicaciones y la correspondencia formal.'
Para -Text 'La propuesta define el alcance funcional de cada módulo, el esfuerzo estimado y, sobre todo, dos escenarios de cronograma de ejecución: uno con un desarrollador dedicado y otro con dos desarrolladores trabajando en paralelo, para que B&S Logistics elija de acuerdo con su prioridad de tiempo y su flujo de caja.'
Para -Text 'Todos los módulos se construyen sobre el núcleo transversal de la plataforma (seguridad, roles y auditoría), con acceso diferenciado por perfil de usuario: cada persona ve únicamente las funciones y los datos que su rol autoriza.'

# ============================================================
# 2. ALCANCE FUNCIONAL
# ============================================================
Para -Text '2. Alcance Funcional' -Style $stH1

Para -Text '2.1 Núcleo Transversal de Seguridad y Roles (base común)' -Style $stH2
Para -Text 'Requisito previo de todos los módulos. Entrega la plataforma base sobre la que se construye el resto:'
Bullet 'Autenticación de usuarios y gestión de cuentas (ASP.NET Identity).'
Bullet 'Control de acceso por roles y permisos (RBAC): módulos, pantallas y acciones por perfil; administración de usuarios, roles y asignaciones.'
Bullet 'Auditoría de operaciones: quién creó, modificó o anuló cada registro y cuándo.'
Bullet 'Shell de navegación de la plataforma con menú dinámico según el rol del usuario.'
Bullet 'Esqueleto de Arquitectura Limpia y patrón de trabajo para los módulos siguientes.'

Para -Text '2.2 Talento Humano' -Style $stH2
Para -Text 'Administración del ciclo completo del colaborador, desde el ingreso hasta el egreso:'
Bullet 'Expediente digital del empleado: datos personales, contratos, documentos adjuntos con alertas de vencimiento.'
Bullet 'Estructura organizacional: áreas, cargos, jefaturas y jerarquías.'
Bullet 'Ausentismo: vacaciones, permisos, licencias y enfermedad con flujos de aprobación por rol (solicitud del empleado → aprobación de la jefatura → control de RRHH).'
Bullet 'Control de asistencia y tardanzas, con integración futura a dispositivos biométricos.'
Bullet 'Evaluaciones de desempeño periódicas con formularios configurables.'
Bullet 'Reportes: vacaciones pendientes, rotación, headcount por área y contratos por vencer.'
Para -Text 'Roles involucrados: RRHH (administración), jefaturas (aprobación), empleados (autoservicio de solicitudes y consultas), gerencia (reportes).' -Size 10

Para -Text '2.3 Compras' -Style $stH2
Para -Text 'Ciclo completo de abastecimiento interno, desde el requerimiento del área hasta la recepción del bien:'
Bullet 'Requisición de compra por área con justificación, presupuesto y adjuntos.'
Bullet 'Flujo de aprobación multinivel configurable por montos y roles.'
Bullet 'Solicitud de cotizaciones a proveedores y comparativo para decisión.'
Bullet 'Orden de compra con estados: emitida, enviada, parcialmente recibida, recibida, anulada.'
Bullet 'Recepción de bienes con conexión directa al módulo de Inventarios.'
Bullet 'Registro de facturas de proveedor y conciliación contra recepciones.'
Bullet 'Historial por proveedor y por artículo; reportes de compras del período.'

Para -Text '2.4 Gestión de Asociados de Negocio' -Style $stH2
Para -Text 'Maestro único de terceros del negocio, consumido por los demás módulos (Compras, Mantenimiento y la plataforma operativa):'
Bullet 'Ficha única por asociado: proveedores, clientes, aliados, transportistas y contratistas.'
Bullet 'Proceso de homologación (onboarding) con checklist documental por tipo de asociado.'
Bullet 'Documentación legal y certificaciones con vigencias y alertas automáticas de vencimiento.'
Bullet 'Estados del asociado: potencial, en homologación, activo, suspendido y retirado.'
Bullet 'Evaluación de desempeño de proveedores: cumplimiento, calidad y plazos.'
Bullet 'Directorio de contactos por asociado con historial de interacciones.'

Para -Text '2.5 Inventarios' -Style $stH2
Para -Text 'Control de existencias con trazabilidad completa, integrado con Compras y con la operación:'
Bullet 'Catálogo de artículos: SKU, categorías, unidades de medida e imágenes.'
Bullet 'Multi-bodega con ubicaciones (pasillo / estante / nivel).'
Bullet 'Movimientos: ingresos, egresos, transferencias entre bodegas y ajustes.'
Bullet 'Kardex valorizado por artículo con costo promedio ponderado.'
Bullet 'Conteos físicos y cíclicos con ajustes tras aprobación de diferencias.'
Bullet 'Puntos de mínimo y máximo con alertas de reposición vinculadas a Compras.'
Bullet 'Trazabilidad por lote, serie y documento origen de cada movimiento.'

Para -Text '2.6 Mantenimiento' -Style $stH2
Para -Text 'Gestión de activos y del trabajo de mantenimiento preventivo y correctivo:'
Bullet 'Inventario técnico de activos y equipos: etiqueta (tag), ubicación y criticidad.'
Bullet 'Planes de mantenimiento preventivo por calendario o por contador de uso.'
Bullet 'Órdenes de trabajo correctivas y preventivas con estados y prioridades.'
Bullet 'Asignación de técnicos y aprobación de ejecución según el rol.'
Bullet 'Consumo de repuestos vinculado a Inventarios con descargo automático.'
Bullet 'Historial y costos acumulados por activo; indicadores de cumplimiento del plan, MTTR y disponibilidad.'

Para -Text '2.7 Notificaciones' -Style $stH2
Para -Text 'Motor transversal de comunicaciones de la plataforma, con eventos originados por todos los módulos:'
Bullet 'Motor central de notificaciones con suscripción por eventos.'
Bullet 'Plantillas configurables por evento para correo electrónico (SMTP) y WhatsApp Business API.'
Bullet 'Alertas transversales: vencimiento de documentos de asociados, solicitudes pendientes de aprobación, mínimos de inventario, oficios por vencer y órdenes de trabajo por vencer.'
Bullet 'Centro de notificaciones dentro de la plataforma (bandeja del usuario).'
Bullet 'Bitácora de envíos con estado (enviado, entregado, fallido) y reintentos automáticos.'
Bullet 'Configuración de destinatarios y reglas de envío por rol.'

Para -Text '2.8 Control de Oficios' -Style $stH2
Para -Text 'Administración de la correspondencia formal interna y externa:'
Bullet 'Radicación de oficios con numeración automática por serie.'
Bullet 'Clasificación por tipo, dependencia y asunto.'
Bullet 'Flujo del documento: elaboración → revisión → firma → emisión → respuesta.'
Bullet 'Asignación de responsable de respuesta con plazos y alertas de vencimiento.'
Bullet 'Archivo digital adjunto (PDF/Word) por oficio con búsqueda avanzada.'
Bullet 'Reportes: oficios recibidos y emitidos por período, y pendientes de respuesta.'

# ============================================================
# 3. ARQUITECTURA
# ============================================================
Para -Text '3. Arquitectura y Estándares de Ingeniería' -Style $stH1
Para -Text 'Los siete módulos comparten la misma base tecnológica y los mismos estándares de calidad ya planteados en la propuesta marco de la plataforma:'
Bullet 'Arquitectura Limpia (Clean Architecture) con separación de capas: dominio, aplicación, infraestructura y presentación. Las reglas de negocio quedan independientes del framework y de la base de datos.'
Bullet 'C# sobre .NET 8 (LTS) con ASP.NET MVC; Entity Framework Core como ORM con migraciones versionadas.'
Bullet 'Base de datos SQL Server con respaldos automatizados.'
Bullet 'Seguridad: ASP.NET Identity, control de acceso por roles (RBAC), cifrado de datos sensibles y cumplimiento OWASP Top 10.'
Bullet 'Auditoría y trazabilidad con registro estructurado de eventos.'
Bullet 'Frontend responsivo (Bootstrap 5) con exportación a PDF y Excel desde cada módulo.'
Bullet 'Pruebas automatizadas de la lógica de negocio y pruebas de integración sobre los flujos críticos de cada módulo.'

# ============================================================
# 4. METODOLOGIA DE ESTIMACION
# ============================================================
Para -Text '4. Metodología de Estimación y Supuestos' -Style $stH1
Para -Text 'El esfuerzo se expresa en horas equivalentes de ingeniería (análisis, construcción, pruebas y documentación). Las duraciones calendario del cronograma suponen dedicación exclusiva del equipo y una productividad incrementada mediante el uso intensivo de automatización del desarrollo — generación asistida de código, refactorización continua y pruebas automatizadas —, práctica estándar de trabajo de Versoftec. Por ello, el cronograma calendario es más compacto que lo que sugeriría la conversión directa de horas a jornadas tradicionales.'
Para -Text 'Supuestos de la estimación:'
Bullet 'B&S Logistics designa un líder interno (Product Owner) con disponibilidad mínima de 4 horas semanales para validar requerimientos y asistir a las demos.'
Bullet 'Los usuarios clave de cada módulo participan en el levantamiento y en la validación final (UAT).'
Bullet 'Cada módulo incluye una ronda de ajustes derivada de la UAT; los cambios de alcance mayores se estiman aparte.'
Bullet 'La integración con el módulo operativo en producción se realiza mediante servicios o APIs, según la capacidad de integración que presente la plataforma actual.'
Bullet 'La migración de datos históricos incluye las herramientas y plantillas de carga; la limpieza y depuración de los datos es responsabilidad del cliente.'
Bullet 'El módulo de Notificaciones contempla los costos de consumo de terceros (SMTP, WhatsApp Business API) como gasto operativo del cliente, según el detalle de la propuesta marco.'

# ============================================================
# 5. ESFUERZO POR MODULO
# ============================================================
Para -Text '5. Esfuerzo Estimado por Módulo' -Style $stH1
Para -Text 'Nota de transparencia: las cifras son estimaciones referenciales basadas en la complejidad funcional descrita y en el mercado de desarrollo de software empresarial en Ecuador. El valor definitivo se cierra tras la Fase 0 de levantamiento. Los costos se expresan en USD y no incluyen IVA.'
Para -Text 'El desglose siguiente resume el esfuerzo equivalente por módulo y por disciplina, junto con la inversión estimada. La Fase 0 (núcleo transversal) y la fase de cierre benefician a todos los módulos.'
T -Headers @('Módulo / Fase','Análisis y diseño','Backend y datos','Frontend','Pruebas y documentación','Total (h)','Inversión estimada (USD)') -Rows @(
  @('0. Núcleo transversal (seguridad, RBAC, auditoría, shell)','40','120','50','30','240','$2.000'),
  @('1. Talento Humano','50','160','110','40','360','$7.500'),
  @('2. Compras','40','140','100','40','320','$6.500'),
  @('3. Gestión de Asociados de Negocio','30','100','80','30','240','$5.000'),
  @('4. Inventarios','50','170','120','40','380','$7.500'),
  @('5. Mantenimiento','40','120','90','30','280','$5.500'),
  @('6. Notificaciones','25','90','60','25','200','$4.000'),
  @('7. Control de Oficios','20','80','60','20','180','$3.500'),
  @('Cierre: pruebas integrales, correcciones, despliegue y capacitación','—','—','—','—','200','$3.000'),
  @('TOTAL','—','—','—','—','2.400','$44.500')
)
Para -Text '5.1 Modalidades de pago propuestas' -Style $stH2
Bullet 'Por hitos: 30% de anticipo de módulo + 70% contra entrega validada de cada módulo (de acuerdo con el desglose anterior).'
Bullet 'Mensualización: posible fraccionamiento del valor total estimado en cuotas mensuales durante la vigencia del cronograma del escenario elegido (1 o 2 desarrolladores).'
Bullet 'El escenario con 2 desarrolladores concentra la misma inversión total en aproximadamente la mitad del tiempo, con cuotas mensuales mayores pero una puesta en producción más temprana.'

# ============================================================
# 6. PLAN CON 1 DESARROLLADOR
# ============================================================
Para -Text '6. Plan de Trabajo — Escenario con 1 Desarrollador' -Style $stH1
Para -Text 'Con un desarrollador dedicado a tiempo completo, los módulos se construyen en secuencia, entregando uno funcional cada 2 a 6 semanas. Es el escenario de menor inversión mensual, con puesta en producción completa en aproximadamente 8 a 9 meses.'
T -Headers @('Orden','Módulo / Actividad','Duración','Semanas','Entregable clave') -Rows @(
  @('0','Núcleo transversal (seguridad, RBAC, auditoría, shell)','3 sem','S1 – S3','Plataforma base segura con usuarios y roles'),
  @('1','Gestión de Asociados de Negocio (maestro único temprano)','3 sem','S4 – S6','Maestro de terceros consumible por otros módulos'),
  @('2','Talento Humano','5 sem','S7 – S11','Expedientes, vacaciones y aprobaciones operativos'),
  @('3','Compras','5 sem','S12 – S16','Requisición → aprobación → orden → recepción'),
  @('4','Inventarios','6 sem','S17 – S22','Kardex valorizado y movimientos multi-bodega'),
  @('5','Mantenimiento','4 sem','S23 – S26','Planes preventivos y órdenes de trabajo'),
  @('6','Notificaciones','3 sem','S27 – S29','Motor de alertas email/WhatsApp operativo'),
  @('7','Control de Oficios','3 sem','S30 – S32','Radicación y seguimiento con alertas'),
  @('—','Cierre: pruebas integrales, UAT global, despliegue y capacitación','4 sem','S33 – S36','Plataforma administrativa completa en producción')
)
Para -Text 'Duración total: 36 semanas ≈ 8 a 9 meses de calendario, incluyendo margen para correctivos de UAT.' -Bold

# ============================================================
# 7. PLAN CON 2 DESARROLLADORES
# ============================================================
Para -Text '7. Plan de Trabajo — Escenario con 2 Desarrolladores' -Style $stH1
Para -Text 'Con dos desarrolladores a tiempo completo, el núcleo transversal se construye en pareja durante las dos primeras semanas y, a partir de la semana 3, los módulos avanzan en paralelo en dos frentes. La puesta en producción completa se alcanza en aproximadamente 4 a 4.5 meses — casi la mitad del tiempo del escenario individual.'
T -Headers @('Semanas','Desarrollador A','Desarrollador B') -Rows @(
  @('S1 – S2','Núcleo transversal (construcción conjunta)','Núcleo transversal (construcción conjunta)'),
  @('S3 – S6','Talento Humano','Gestión de Asociados de Negocio (S3–S4) y Notificaciones (S5–S6)'),
  @('S7 – S10','Compras','Inventarios (inicio)'),
  @('S11 – S13','Mantenimiento','Inventarios (cierre, S11) y Control de Oficios (S12–S13)'),
  @('S14 – S16','Pruebas integrales, correcciones, despliegue y capacitación (conjunto)','Pruebas integrales, correcciones, despliegue y capacitación (conjunto)')
)
Para -Text 'Duración total: 16 semanas ≈ 4 a 4.5 meses de calendario, incluyendo margen para correctivos de UAT.' -Bold
Para -Text 'Nota: el módulo de Notificaciones se adelanta intencionalmente (semanas 5–6) para que el resto de los módulos emita sus alertas sobre el motor ya operativo, y el maestro de Asociados de Negocio se construye primero entre los módulos de negocio porque Compras, Mantenimientos y la plataforma operativa lo consumen.'

# ============================================================
# 7.1 CRONOGRAMA GANTT
# ============================================================
Para -Text '7.1 Cronograma de Calendario (Diagrama de Gantt)' -Style $stH2
Para -Text 'Ambos escenarios parten del 1 de diciembre de 2026. Las barras sombreadas indican los meses de actividad de cada módulo; la fecha de fin incluye el margen de correctivos de UAT.'

Para -Text 'Escenario A — 1 Desarrollador (inicio: 1 de diciembre de 2026 · término estimado: 31 de agosto de 2027)' -Style $stH3 -Bold
GanttTable -Rows @(
  @('Núcleo transversal', $colorNucleo, 1, 3),
  @('Asociados de Negocio', $colorAsociados, 4, 6),
  @('Talento Humano', $colorTalento, 7, 11),
  @('Compras', $colorCompras, 12, 16),
  @('Inventarios', $colorInventarios, 17, 22),
  @('Mantenimiento', $colorMantenimiento, 23, 26),
  @('Notificaciones', $colorNotificaciones, 27, 29),
  @('Control de Oficios', $colorOficios, 30, 32),
  @('Cierre y puesta en producción', $colorCierre, 33, 36)
)

Para -Text 'Escenario B — 2 Desarrolladores (inicio: 1 de diciembre de 2026 · término estimado: 18 de marzo de 2027)' -Style $stH3 -Bold
GanttTable -Rows @(
  @('Núcleo transversal (A+B)', $colorNucleo, 1, 2),
  @('Talento Humano (Dev A)', $colorTalento, 3, 6),
  @('Compras (Dev A)', $colorCompras, 7, 10),
  @('Mantenimiento (Dev A)', $colorMantenimiento, 11, 13),
  @('Asociados de Negocio (Dev B)', $colorAsociados, 3, 4),
  @('Notificaciones (Dev B)', $colorNotificaciones, 5, 6),
  @('Inventarios (Dev B)', $colorInventarios, 7, 11),
  @('Control de Oficios (Dev B)', $colorOficios, 12, 13),
  @('Cierre y puesta en producción (A+B)', $colorCierre, 14, 16)
)

# ============================================================
# 8. COMPARACION DE ESCENARIOS
# ============================================================
Para -Text '8. Comparación de Escenarios y Recomendación' -Style $stH1
T -Headers @('Criterio','1 Desarrollador','2 Desarrolladores') -Rows @(
  @('Esfuerzo total estimado','~2.400 h','~2.400 h (igual)'),
  @('Duración calendario total','8 – 9 meses','4 – 4.5 meses'),
  @('Primera entrega usable','Semana 3 (núcleo base)','Semana 2 (núcleo base)'),
  @('Ritmo de entregas','Un módulo cada 3–6 semanas, en secuencia','Dos frentes simultáneos desde la semana 3'),
  @('Riesgo de dependencia (una sola persona)','Alto','Bajo — redundancia de conocimiento en el equipo'),
  @('Inversión total del proyecto (igual en ambos escenarios)','$44.500','$44.500'),
  @('Inversión mensual durante el proyecto','Menor, distribuida en 8–9 meses','Mayor, concentrada en 4–4.5 meses'),
  @('Capacidad de reacción ante cambios de alcance','Limitada','Mayor — revisión cruzada y reparto dinámico')
)
Para -Text 'Recomendación de Versoftec: el escenario con 2 desarrolladores es el que mejor protege el interés de B&S Logistics. Reduce el time-to-market a menos de la mitad, elimina el riesgo operativo de depender de una sola persona durante casi un año y permite incorporar cambios de alcance sin detener el avance. El escenario con 1 desarrollador es plenamente viable si la prioridad es reducir la inversión mensual y no existe urgencia por la puesta en producción completa.' -Bold

# ============================================================
# 9. ENTREGABLES
# ============================================================
Para -Text '9. Entregables, Garantía y Metodología de Trabajo' -Style $stH1
Bullet 'Entrega incremental: cada módulo se pone a disposición de B&S Logistics funcional y validado antes de iniciar el siguiente (en el escenario de 2 desarrolladores, los dos frentes entregan de forma alternada).'
Bullet 'Manual Técnico y Manual de Usuario por cada módulo, junto con la Caracterización Funcional documentada.'
Bullet 'Capacitación al personal encargado del proceso de cada módulo durante su puesta en producción.'
Bullet 'Metodología ágil con demos quincenales de avance funcional.'
Bullet 'Garantía de 30 días post-entrega por módulo sobre defectos reportados.'
Bullet 'Accesos para todos los usuarios que B&S Logistics defina, con la configuración de roles y permisos correspondiente.'

# ============================================================
# 10. PROXIMOS PASOS
# ============================================================
Para -Text '10. Próximos Pasos' -Style $stH1
Bullet 'Reunión de validación de esta propuesta y selección del escenario de ejecución (1 o 2 desarrolladores).'
Bullet 'Definición de la fecha de inicio y del calendario definitivo de demos y validaciones.'
Bullet 'Inicio de la Fase 0 (núcleo transversal) con levantamiento detallado de roles y permisos por perfil de usuario.'
Bullet 'Designación del Product Owner interno y de los usuarios clave por módulo.'
Para -Text ''
Para -Text 'Garantía de Versoftec: trabajamos por hitos verificables con aceptación formal del usuario. Ustedes ven y validan la funcionalidad real en cada módulo antes de avanzar. Sin sorpresas, sin cajas negras.' -Bold
Para -Text ''
Para -Text 'VERSOFTEC — Construimos su ventaja competitiva, línea por línea. Ing. Xavier Vera Barros · xavier.vera.barros@gmail.com · Propuesta confidencial. Todos los derechos reservados © 2026.' -Size 10

$doc.Save()
$doc.Close(0)
$word.Quit()
[System.Runtime.Interopservices.Marshal]::ReleaseComObject($sel) | Out-Null
[System.Runtime.Interopservices.Marshal]::ReleaseComObject($doc) | Out-Null
[System.Runtime.Interopservices.Marshal]::ReleaseComObject($word) | Out-Null
Write-Host "OK: $dest"
