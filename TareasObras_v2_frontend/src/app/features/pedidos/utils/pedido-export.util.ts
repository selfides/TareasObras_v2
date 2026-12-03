import { LineaPedidoDto, PedidoDetailDto, TIPO_LINEA_PEDIDO } from '../../../core/models/pedidos.models';
import { ConfiguracionEmpresaDto } from '../../../core/services/configuracion-empresa.service';

function escapeHtml(text: string | null | undefined): string {
  if (!text) return '';
  return text
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

function formatMedidas(l: LineaPedidoDto): string {
  if (l.tipo === TIPO_LINEA_PEDIDO.Barra && l.largoMm) {
    return `L=${l.largoMm} mm${l.metrosLinealesTotales ? ` (${l.metrosLinealesTotales.toFixed(2)} ml)` : ''}`;
  }
  if ((l.tipo === TIPO_LINEA_PEDIDO.Vidrio || l.tipo === TIPO_LINEA_PEDIDO.Chapa) && l.anchoMm && l.altoMm) {
    const esp = l.espesorMm ? ` · e=${l.espesorMm} mm` : '';
    const m2 = l.metrosCuadradosTotales ? ` (${l.metrosCuadradosTotales.toFixed(2)} m²)` : '';
    return `${l.anchoMm} × ${l.altoMm} mm${esp}${m2}`;
  }
  return '—';
}

function formatAcabado(l: LineaPedidoDto): string {
  if (!l.acabadoTexto) return '';
  if (l.acabadoInteriorTexto) {
    return `Ext: ${l.acabadoTexto} / Int: ${l.acabadoInteriorTexto}`;
  }
  return l.acabadoTexto;
}

export function buildPedidoWhatsAppText(
  pedido: PedidoDetailDto,
  empresa?: ConfiguracionEmpresaDto | null
): string {
  const lines: string[] = [];
  const emisor = empresa?.nombreComercial?.trim();
  lines.push(emisor ? `*${emisor} — PEDIDO ${pedido.numero}*` : `*PEDIDO ${pedido.numero}*`);
  if (pedido.proveedorNombre) lines.push(`Proveedor: ${pedido.proveedorNombre}`);
  lines.push(`Destino: ${pedido.obraNombre ? `${pedido.obraCodigo ?? ''} - ${pedido.obraNombre}`.trim() : 'Stock / Taller'}`);
  const direccionEntrega = pedido.direccionEntrega?.trim() || empresa?.direccionEntregaDefecto?.trim();
  if (direccionEntrega) lines.push(`Entrega: ${direccionEntrega}`);
  if (pedido.fechaEntregaPrevista) {
    lines.push(`Fecha prevista: ${new Date(pedido.fechaEntregaPrevista).toLocaleDateString('es-ES')}`);
  }
  lines.push('');

  const grouped = new Map<string, LineaPedidoDto[]>();
  for (const l of pedido.lineas) {
    const key = l.familiaNombre || l.tipoNombre;
    if (!grouped.has(key)) grouped.set(key, []);
    grouped.get(key)!.push(l);
  }

  let croquisIdx = 0;
  for (const [familia, items] of grouped.entries()) {
    lines.push(`*▸ ${familia.toUpperCase()}*`);
    for (const l of items) {
      const ref = l.referencia ? `[${l.referencia}] ` : '';
      const med = formatMedidas(l);
      const acab = formatAcabado(l);
      let extra = '';
      if (med !== '—') extra += ` | ${med}`;
      if (acab) extra += ` | ${acab}`;
      if (l.adjuntos.length > 0) {
        croquisIdx++;
        extra += ` | *Ver Croquis #${croquisIdx}*`;
      }
      if (l.observaciones) extra += ` (${l.observaciones})`;
      lines.push(`- ${l.cantidad} ${l.unidad} · ${ref}${l.descripcion}${extra}`);
    }
    lines.push('');
  }

  if (pedido.observaciones) {
    lines.push(`Notas: ${pedido.observaciones}`);
  }

  return lines.join('\n').trim();
}

export function openPedidoPrintWindow(
  pedido: PedidoDetailDto,
  empresa?: ConfiguracionEmpresaDto | null
): void {
  const win = window.open('', '_blank', 'width=980,height=800');
  if (!win) return;

  const grouped = new Map<string, LineaPedidoDto[]>();
  for (const l of pedido.lineas) {
    const key = l.familiaNombre || l.tipoNombre;
    if (!grouped.has(key)) grouped.set(key, []);
    grouped.get(key)!.push(l);
  }

  interface CroquisAnexo {
    index: number;
    linea: LineaPedidoDto;
    svg?: string;
    referenciaCara?: string;
    nombreArchivo: string;
    observaciones?: string;
  }

  const anexos: CroquisAnexo[] = [];
  const lineaToCroquis = new Map<string, number[]>();

  for (const l of pedido.lineas) {
    if (l.adjuntos.length > 0) {
      const idxs: number[] = [];
      for (const adj of l.adjuntos) {
        const idx = anexos.length + 1;
        idxs.push(idx);
        anexos.push({
          index: idx,
          linea: l,
          svg: adj.svgLimpio,
          referenciaCara: adj.referenciaCara,
          nombreArchivo: adj.nombreArchivoOriginal,
          observaciones: adj.observaciones,
        });
      }
      lineaToCroquis.set(l.id, idxs);
    }
  }

  let sectionsHtml = '';
  for (const [familia, items] of grouped.entries()) {
    const subUds = items.reduce((s, x) => s + x.cantidad, 0);
    const subMl = items.reduce((s, x) => s + (x.metrosLinealesTotales ?? 0), 0);
    const subM2 = items.reduce((s, x) => s + (x.metrosCuadradosTotales ?? 0), 0);
    const subKg = items.reduce((s, x) => s + (x.pesoTotalKg ?? 0), 0);

    const rowsHtml = items
      .map((l) => {
        const idxs = lineaToCroquis.get(l.id);
        const croquisTag = idxs?.length
          ? `<div class="croquis-ref">Ver Croquis #${idxs.join(', #')}</div>`
          : '';
        const acab = formatAcabado(l);
        return `
          <tr>
            <td>${l.orden}</td>
            <td>
              ${l.referencia ? `<span class="ref">${escapeHtml(l.referencia)}</span> ` : ''}
              <strong>${escapeHtml(l.descripcion)}</strong>
              ${l.material ? `<div class="muted">${escapeHtml(l.material)}</div>` : ''}
              ${l.observaciones ? `<div class="muted">${escapeHtml(l.observaciones)}</div>` : ''}
              ${croquisTag}
            </td>
            <td>${escapeHtml(formatMedidas(l))}</td>
            <td>${escapeHtml(acab || '—')}</td>
            <td class="num">${l.cantidad} ${escapeHtml(l.unidad)}</td>
          </tr>`;
      })
      .join('');

    const subParts: string[] = [`Uds: ${subUds}`];
    if (subMl > 0) subParts.push(`Total: ${subMl.toFixed(2)} ml`);
    if (subM2 > 0) subParts.push(`Total: ${subM2.toFixed(2)} m²`);
    if (subKg > 0) subParts.push(`Total: ${subKg.toFixed(2)} kg`);

    sectionsHtml += `
      <div class="group-title">${escapeHtml(familia)}</div>
      <table>
        <thead>
          <tr>
            <th style="width:36px">#</th>
            <th>Referencia / Descripción</th>
            <th style="width:190px">Medidas (mm)</th>
            <th style="width:170px">Acabado</th>
            <th style="width:100px" class="num">Cantidad</th>
          </tr>
        </thead>
        <tbody>${rowsHtml}</tbody>
        <tfoot>
          <tr>
            <td colspan="5" class="subtotal">Subtotal ${escapeHtml(familia)}: ${subParts.join(' · ')}</td>
          </tr>
        </tfoot>
      </table>`;
  }

  let anexoHtml = '';
  if (anexos.length > 0) {
    const cardsHtml = anexos
      .map(
        (a) => `
        <div class="croquis-card">
          <div class="croquis-head">
            <strong>Croquis #${a.index}</strong> · Línea #${a.linea.orden} (${a.linea.cantidad} ${escapeHtml(a.linea.unidad)})
          </div>
          <div class="croquis-sub">
            ${escapeHtml(a.linea.descripcion)}
            ${a.linea.anchoMm && a.linea.altoMm ? ` · <strong>${a.linea.anchoMm} × ${a.linea.altoMm} mm</strong>` : ''}
            ${a.linea.espesorMm ? ` · e=${a.linea.espesorMm} mm` : ''}
          </div>
          ${a.referenciaCara ? `<div class="cara-badge">${escapeHtml(a.referenciaCara)}</div>` : ''}
          <div class="svg-box">
            ${a.svg ? a.svg : `<div class="muted">Archivo adjunto: ${escapeHtml(a.nombreArchivo)} (ver fichero original)</div>`}
          </div>
          ${a.observaciones ? `<div class="muted" style="margin-top:6px">${escapeHtml(a.observaciones)}</div>` : ''}
        </div>`
      )
      .join('');

    anexoHtml = `
      <div class="page-break"></div>
      <h2>Anexo de Croquis y Formas Especiales</h2>
      <div class="croquis-grid">${cardsHtml}</div>`;
  }

  const fechaStr = pedido.fechaPedido ? new Date(pedido.fechaPedido).toLocaleDateString('es-ES') : '';
  const prevStr = pedido.fechaEntregaPrevista
    ? new Date(pedido.fechaEntregaPrevista).toLocaleDateString('es-ES')
    : 'Sin especificar';

  const direccionEntregaFinal = pedido.direccionEntrega?.trim() || empresa?.direccionEntregaDefecto?.trim() || '—';

  const contactoParts: string[] = [];
  if (empresa?.telefono) contactoParts.push(`Tel: ${escapeHtml(empresa.telefono)}`);
  if (empresa?.email) contactoParts.push(escapeHtml(empresa.email));
  if (empresa?.web) contactoParts.push(escapeHtml(empresa.web));

  const empresaHtml = empresa && (empresa.logoDataUrl || empresa.nombreComercial || empresa.razonSocial || empresa.direccionCompleta)
    ? `
      <div class="company-block">
        ${empresa.logoDataUrl ? `<img src="${empresa.logoDataUrl}" alt="Logo" class="company-logo" />` : ''}
        <div class="company-info">
          ${empresa.nombreComercial ? `<div class="company-name">${escapeHtml(empresa.nombreComercial)}</div>` : ''}
          ${empresa.razonSocial && empresa.razonSocial !== empresa.nombreComercial ? `<div class="muted">${escapeHtml(empresa.razonSocial)}</div>` : ''}
          ${empresa.cifNif ? `<div class="muted">CIF/NIF: ${escapeHtml(empresa.cifNif)}</div>` : ''}
          ${empresa.direccionCompleta ? `<div class="muted">${escapeHtml(empresa.direccionCompleta)}</div>` : ''}
          ${contactoParts.length > 0 ? `<div class="muted">${contactoParts.join(' · ')}</div>` : ''}
        </div>
      </div>`
    : '';

  const pieHtml = empresa?.notasPiePedido
    ? `<div class="footer-notes"><strong>Notas de entrega / condiciones:</strong> ${escapeHtml(empresa.notasPiePedido)}</div>`
    : '';

  const html = `<!doctype html>
  <html lang="es">
  <head>
    <meta charset="utf-8" />
    <title>Pedido ${escapeHtml(pedido.numero)}</title>
    <style>
      body { font-family: system-ui, -apple-system, sans-serif; color: #0f172a; margin: 24px; font-size: 13px; }
      .header { display: flex; justify-content: space-between; align-items: flex-start; gap: 16px; border-bottom: 2px solid #0f172a; padding-bottom: 12px; margin-bottom: 18px; }
      .header h1 { margin: 0; font-size: 19px; }
      .company-block { display: flex; align-items: center; gap: 12px; }
      .company-logo { max-height: 62px; max-width: 170px; object-fit: contain; }
      .company-name { font-weight: 700; font-size: 15px; color: #0f172a; }
      .company-info { line-height: 1.35; }
      .doc-title { text-align: right; }
      .meta { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 12px; margin-bottom: 18px; }
      .group-title { font-weight: 700; font-size: 13px; text-transform: uppercase; color: #1e3a8a; margin: 16px 0 6px; }
      table { width: 100%; border-collapse: collapse; margin-bottom: 8px; }
      th, td { border: 1px solid #cbd5e1; padding: 6px 8px; text-align: left; vertical-align: top; }
      th { background: #f1f5f9; font-size: 11px; text-transform: uppercase; color: #475569; }
      .num { text-align: right; white-space: nowrap; font-variant-numeric: tabular-nums; }
      .ref { font-family: monospace; background: #f1f5f9; padding: 1px 4px; border-radius: 3px; font-size: 11px; }
      .muted { color: #64748b; font-size: 11px; margin-top: 2px; }
      .subtotal { background: #f8fafc; font-weight: 600; font-size: 12px; text-align: right; }
      .croquis-ref { display: inline-block; margin-top: 4px; background: #fef3c7; color: #92400e; font-weight: 700; font-size: 11px; padding: 1px 6px; border-radius: 4px; }
      .footer-notes { margin-top: 18px; padding: 10px 12px; border: 1px solid #e2e8f0; border-radius: 6px; background: #f8fafc; font-size: 11px; color: #334155; }
      .page-break { page-break-before: always; }
      .croquis-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 14px; }
      .croquis-card { border: 1px solid #cbd5e1; border-radius: 8px; padding: 10px; break-inside: avoid; }
      .croquis-head { font-size: 13px; margin-bottom: 4px; }
      .croquis-sub { font-size: 12px; color: #334155; margin-bottom: 6px; }
      .cara-badge { display: inline-block; background: #fef3c7; color: #92400e; font-weight: 700; font-size: 11px; padding: 2px 6px; border-radius: 4px; margin-bottom: 6px; }
      .svg-box { height: 220px; border: 1px solid #e2e8f0; border-radius: 6px; padding: 6px; display: flex; align-items: center; justify-content: center; background: #fff; }
      .svg-box svg { max-width: 100%; max-height: 100%; }
      @media print { body { margin: 10mm; } .no-print { display: none; } }
    </style>
  </head>
  <body>
    <div class="no-print" style="margin-bottom:14px;text-align:right">
      <button onclick="window.print()" style="padding:8px 16px;background:#2563eb;color:#fff;border:none;border-radius:6px;cursor:pointer;font-weight:600">
        Imprimir / Guardar PDF
      </button>
    </div>

    <div class="header">
      ${empresaHtml || `<div><h1>HOJA DE PEDIDO · ${escapeHtml(pedido.numero)}</h1><div class="muted">Fecha de emisión: ${fechaStr} · Estado: ${escapeHtml(pedido.estadoNombre)}</div></div>`}
      <div class="doc-title">
        ${empresaHtml ? `<h1>PEDIDO · ${escapeHtml(pedido.numero)}</h1><div class="muted">Emisión: ${fechaStr} · Estado: ${escapeHtml(pedido.estadoNombre)}</div>` : ''}
        <div style="margin-top:4px"><strong>Entrega prevista:</strong> ${prevStr}</div>
        ${pedido.referenciaProveedor ? `<div class="muted">Ref. proveedor: ${escapeHtml(pedido.referenciaProveedor)}</div>` : ''}
      </div>
    </div>

    <div class="meta">
      <div>
        <strong>Proveedor:</strong> ${escapeHtml(pedido.proveedorNombre || 'Sin asignar')}<br/>
        <strong>Obra / Destino:</strong> ${pedido.obraNombre ? escapeHtml(`${pedido.obraCodigo ?? ''} - ${pedido.obraNombre}`) : 'Stock / Taller'}
      </div>
      <div>
        <strong>Dirección de entrega:</strong> ${escapeHtml(direccionEntregaFinal)}<br/>
        <strong>Observaciones:</strong> ${escapeHtml(pedido.observaciones || '—')}
      </div>
    </div>

    ${sectionsHtml}
    ${pieHtml}
    ${anexoHtml}
  </body>
  </html>`;

  win.document.open();
  win.document.write(html);
  win.document.close();
}
