import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { SkeletonModule } from 'primeng/skeleton';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { CheckboxModule } from 'primeng/checkbox';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { AuthService } from '../../../core/auth/auth.service';
import { ObrasService } from '../../../core/services/obras.service';
import { ProveedoresService } from '../../../core/services/proveedores.service';
import { FamiliasMaterialService } from '../../../core/services/familias-material.service';
import { AcabadosService } from '../../../core/services/acabados.service';
import { PedidosService } from '../../../core/services/pedidos.service';
import { ObraListDto, ProveedorDto } from '../../../core/models';
import {
  AcabadoDto,
  AdjuntoLineaPedidoDto,
  ESTADO_PEDIDO,
  EstadoPedido,
  FamiliaMaterialDto,
  LineaPedidoDto,
  PedidoDetailDto,
  SaveLineaPedidoRequest,
  TIPO_LINEA_PEDIDO,
  TipoLineaPedido,
  UNIDAD_PRECIO_PEDIDO,
  UnidadPrecioPedido,
} from '../../../core/models/pedidos.models';

@Component({
  selector: 'app-pedido-detail',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    DialogModule,
    InputNumberModule,
    InputTextModule,
    SelectModule,
    SkeletonModule,
    TableModule,
    TagModule,
    TextareaModule,
    ToastModule,
    TooltipModule,
    CheckboxModule,
    ConfirmDialogModule,
  ],
  providers: [MessageService, ConfirmationService],
  template: `
    <p-toast />
    <p-confirmDialog />

    <div class="space-y-5">
      @if (loading() && !pedido()) {
        <div class="space-y-4">
          <p-skeleton height="60px" />
          <p-skeleton height="180px" />
          <p-skeleton height="240px" />
        </div>
      }

      @if (pedido(); as ped) {
        <!-- Cabecera superior -->
        <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
          <div class="flex items-center gap-3">
            <a routerLink="/pedidos">
              <p-button icon="pi pi-arrow-left" [text]="true" severity="secondary" size="small" />
            </a>
            <div>
              <div class="flex items-center gap-2 flex-wrap">
                <span class="font-mono text-lg font-bold text-surface-900 dark:text-surface-50">
                  {{ ped.numero }}
                </span>
                <p-tag [value]="ped.estadoNombre" [severity]="estadoSeverity(ped.estado)" />
                @if (!ped.obraId) {
                  <span class="text-xs px-2 py-0.5 rounded-full bg-indigo-100 text-indigo-700 font-medium">
                    Stock / Taller
                  </span>
                }
              </div>
              <p class="text-xs text-surface-500 mt-0.5">
                Creado por {{ ped.createdBy || 'Sistema' }} el {{ ped.createdAt | date:'dd/MM/yyyy HH:mm' }}
              </p>
            </div>
          </div>

          <div class="flex flex-wrap gap-2">
            @if (auth.isSupervisor() && ped.estado === ESTADO.Borrador) {
              <p-button
                label="Marcar como Enviado"
                icon="pi pi-send"
                severity="success"
                size="small"
                (onClick)="cambiarEstado(ESTADO.Enviado)"
              />
            }
            @if (auth.isSupervisor() && ped.estado === ESTADO.Enviado) {
              <p-button
                label="Volver a Borrador"
                icon="pi pi-undo"
                severity="secondary"
                [outlined]="true"
                size="small"
                (onClick)="cambiarEstado(ESTADO.Borrador)"
              />
            }
            @if (auth.isSupervisor() && ped.estado !== ESTADO.Cancelado && ped.estado !== ESTADO.Recibido) {
              <p-button
                label="Cancelar pedido"
                icon="pi pi-ban"
                severity="danger"
                [outlined]="true"
                size="small"
                (onClick)="cambiarEstado(ESTADO.Cancelado)"
              />
            }
          </div>
        </div>

        <!-- Resumen rápido -->
        <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
          <div class="bg-white dark:bg-surface-900 rounded-xl p-3.5 border border-surface-200 dark:border-surface-700">
            <p class="text-xs text-surface-500">Líneas</p>
            <p class="text-xl font-bold mt-0.5">{{ ped.lineas.length }}</p>
          </div>
          <div class="bg-white dark:bg-surface-900 rounded-xl p-3.5 border border-surface-200 dark:border-surface-700">
            <p class="text-xs text-surface-500">Total Barras</p>
            <p class="text-xl font-bold text-blue-600 mt-0.5">{{ totalMlBarras() | number:'1.2-2' }} ml</p>
          </div>
          <div class="bg-white dark:bg-surface-900 rounded-xl p-3.5 border border-surface-200 dark:border-surface-700">
            <p class="text-xs text-surface-500">Total Vidrio / Chapa</p>
            <p class="text-xl font-bold text-teal-600 mt-0.5">{{ totalM2Superficie() | number:'1.2-2' }} m²</p>
          </div>
          <div class="bg-white dark:bg-surface-900 rounded-xl p-3.5 border border-surface-200 dark:border-surface-700">
            <p class="text-xs text-surface-500">Importe estimado</p>
            <p class="text-xl font-bold text-surface-900 dark:text-surface-50 mt-0.5">
              {{ ped.totalEstimado | number:'1.2-2' }} €
            </p>
          </div>
        </div>

        <!-- Datos de Cabecera -->
        <div class="bg-white dark:bg-surface-900 rounded-xl p-4 border border-surface-200 dark:border-surface-700 space-y-4">
          <div class="flex items-center justify-between">
            <h2 class="text-sm font-semibold uppercase tracking-wide text-surface-500">Datos del Pedido</h2>
            @if (ped.puedeEditar) {
              <p-button
                label="Guardar cabecera"
                icon="pi pi-save"
                size="small"
                [loading]="savingHeader()"
                (onClick)="guardarCabecera()"
              />
            }
          </div>

          <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
            <div>
              <label class="block text-xs font-medium text-surface-500 mb-1">Obra (vacío = Stock / Taller)</label>
              <p-select
                [options]="obras()"
                [(ngModel)]="headerForm.obraId"
                optionLabel="nombre"
                optionValue="id"
                placeholder="Stock / Taller"
                [showClear]="true"
                [filter]="true"
                [disabled]="!ped.puedeEditar"
                class="w-full"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-surface-500 mb-1">Proveedor</label>
              <p-select
                [options]="proveedores()"
                [(ngModel)]="headerForm.proveedorId"
                optionLabel="nombre"
                optionValue="id"
                placeholder="Seleccionar proveedor..."
                [showClear]="true"
                [filter]="true"
                [disabled]="!ped.puedeEditar"
                class="w-full"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-surface-500 mb-1">Ref. Proveedor / Presupuesto</label>
              <input
                pInputText
                type="text"
                [(ngModel)]="headerForm.referenciaProveedor"
                [disabled]="!ped.puedeEditar"
                placeholder="Opcional"
                class="w-full"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-surface-500 mb-1">Fecha pedido</label>
              <input
                pInputText
                type="date"
                [(ngModel)]="headerForm.fechaPedido"
                [disabled]="!ped.puedeEditar"
                class="w-full"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-surface-500 mb-1">Entrega prevista</label>
              <input
                pInputText
                type="date"
                [(ngModel)]="headerForm.fechaEntregaPrevista"
                [disabled]="!ped.puedeEditar"
                class="w-full"
              />
            </div>

            <div>
              <label class="block text-xs font-medium text-surface-500 mb-1">Dirección de entrega</label>
              <input
                pInputText
                type="text"
                [(ngModel)]="headerForm.direccionEntrega"
                [disabled]="!ped.puedeEditar"
                placeholder="Dirección de obra o taller"
                class="w-full"
              />
            </div>
          </div>

          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Observaciones</label>
            <textarea
              pTextarea
              rows="2"
              [(ngModel)]="headerForm.observaciones"
              [disabled]="!ped.puedeEditar"
              placeholder="Horario de descarga, persona de contacto, notas para proveedor..."
              class="w-full"
            ></textarea>
          </div>
        </div>

        <!-- Líneas del Pedido -->
        <div class="bg-white dark:bg-surface-900 rounded-xl border border-surface-200 dark:border-surface-700 overflow-hidden">
          <div class="p-4 border-b border-surface-200 dark:border-surface-700 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 class="text-base font-semibold text-surface-900 dark:text-surface-50">Líneas del Pedido</h2>
              <p class="text-xs text-surface-500">Todas las medidas físicas se registran en milímetros (mm).</p>
            </div>
            @if (ped.puedeEditar) {
              <div class="flex flex-wrap gap-2">
                <p-button label="+ Accesorio" size="small" [outlined]="true" (onClick)="abrirNuevaLinea(TIPO.Accesorio)" />
                <p-button label="+ Barra / Perfil" size="small" [outlined]="true" severity="info" (onClick)="abrirNuevaLinea(TIPO.Barra)" />
                <p-button label="+ Vidrio" size="small" [outlined]="true" severity="success" (onClick)="abrirNuevaLinea(TIPO.Vidrio)" />
                <p-button label="+ Chapa" size="small" [outlined]="true" severity="warn" (onClick)="abrirNuevaLinea(TIPO.Chapa)" />
                <p-button label="+ Otro" size="small" [outlined]="true" severity="secondary" (onClick)="abrirNuevaLinea(TIPO.Otro)" />
              </div>
            }
          </div>

          <p-table [value]="ped.lineas" styleClass="p-datatable-sm" responsiveLayout="scroll">
            <ng-template #header>
              <tr>
                <th style="width: 3rem">#</th>
                <th>Familia / Tipo</th>
                <th>Ref. y Descripción</th>
                <th>Medidas (mm) y Acabado</th>
                <th class="text-right">Cantidad</th>
                <th class="text-right">Cálculo</th>
                <th class="text-right">Importe</th>
                <th class="text-center">Formas</th>
                <th class="text-right">Acciones</th>
              </tr>
            </ng-template>

            <ng-template #body let-l>
              <tr>
                <td class="text-xs text-surface-400">{{ l.orden }}</td>
                <td>
                  <span [class]="'text-[11px] font-semibold px-2 py-0.5 rounded-full ' + tipoBadgeClass(l.tipo)">
                    {{ l.tipoNombre }}
                  </span>
                  <div class="text-xs text-surface-500 mt-0.5">{{ l.familiaNombre }}</div>
                </td>
                <td>
                  <div class="font-medium text-sm text-surface-900 dark:text-surface-100">
                    @if (l.referencia) {
                      <span class="font-mono text-xs bg-surface-100 dark:bg-surface-800 px-1.5 py-0.5 rounded mr-1">
                        {{ l.referencia }}
                      </span>
                    }
                    {{ l.descripcion }}
                  </div>
                  @if (l.observaciones) {
                    <div class="text-xs text-surface-500 mt-0.5">{{ l.observaciones }}</div>
                  }
                </td>
                <td class="text-xs space-y-1">
                  @if (l.material) {
                    <span class="inline-block mr-2 font-medium text-surface-700 dark:text-surface-300">{{ l.material }}</span>
                  }
                  @if (l.tipo === TIPO.Barra && l.largoMm) {
                    <span class="font-mono bg-blue-50 dark:bg-blue-950 text-blue-700 dark:text-blue-300 px-1.5 py-0.5 rounded">
                      L: {{ l.largoMm }} mm
                    </span>
                  }
                  @if ((l.tipo === TIPO.Vidrio || l.tipo === TIPO.Chapa) && l.anchoMm && l.altoMm) {
                    <span class="font-mono bg-teal-50 dark:bg-teal-950 text-teal-700 dark:text-teal-300 px-1.5 py-0.5 rounded">
                      {{ l.anchoMm }} × {{ l.altoMm }} mm
                      @if (l.espesorMm) { · e={{ l.espesorMm }} mm }
                    </span>
                  }
                  @if (l.acabadoTexto) {
                    <div class="flex items-center gap-1.5 flex-wrap">
                      <span class="inline-flex items-center gap-1 px-1.5 py-0.5 rounded bg-surface-100 dark:bg-surface-800">
                        @if (l.acabadoColorHex) {
                          <span class="w-2.5 h-2.5 rounded-full border border-surface-300" [style.background]="l.acabadoColorHex"></span>
                        }
                        <span>{{ l.acabadoInteriorTexto ? 'Ext: ' : '' }}{{ l.acabadoTexto }}</span>
                      </span>
                      @if (l.acabadoInteriorTexto) {
                        <span class="inline-flex items-center gap-1 px-1.5 py-0.5 rounded bg-purple-50 dark:bg-purple-950 text-purple-700 dark:text-purple-300">
                          @if (l.acabadoInteriorColorHex) {
                            <span class="w-2.5 h-2.5 rounded-full border border-surface-300" [style.background]="l.acabadoInteriorColorHex"></span>
                          }
                          <span>Int: {{ l.acabadoInteriorTexto }}</span>
                        </span>
                      }
                    </div>
                  }
                </td>
                <td class="text-right font-medium text-sm whitespace-nowrap">
                  {{ l.cantidad | number:'1.0-3' }} {{ l.unidad }}
                </td>
                <td class="text-right font-mono text-xs whitespace-nowrap text-surface-600 dark:text-surface-300">
                  @if (l.metrosLinealesTotales) {
                    {{ l.metrosLinealesTotales | number:'1.2-3' }} ml
                  } @else if (l.metrosCuadradosTotales) {
                    {{ l.metrosCuadradosTotales | number:'1.2-3' }} m²
                    <div class="text-[10px] text-surface-400">({{ l.metrosCuadradosUnitarios | number:'1.2-4' }} m²/ud)</div>
                  } @else {
                    —
                  }
                </td>
                <td class="text-right font-mono text-sm whitespace-nowrap">
                  @if (l.importeEstimado !== null && l.importeEstimado !== undefined) {
                    {{ l.importeEstimado | number:'1.2-2' }} €
                    <div class="text-[10px] text-surface-400">{{ l.precioUnitario | number:'1.2-2' }} {{ l.unidadPrecioNombre }}</div>
                  } @else {
                    <span class="text-surface-400">—</span>
                  }
                </td>
                <td class="text-center">
                  @if (l.tipo === TIPO.Vidrio || l.tipo === TIPO.Chapa || l.adjuntos.length > 0) {
                    <p-button
                      [label]="l.adjuntos.length > 0 ? 'FORMA (' + l.adjuntos.length + ')' : 'Adjuntar'"
                      [icon]="l.adjuntos.length > 0 ? 'pi pi-paperclip' : 'pi pi-upload'"
                      [severity]="l.adjuntos.length > 0 ? 'warn' : 'secondary'"
                      [outlined]="l.adjuntos.length === 0"
                      size="small"
                      (onClick)="abrirAdjuntos(l)"
                    />
                  } @else {
                    <span class="text-surface-300">—</span>
                  }
                </td>
                <td class="text-right whitespace-nowrap">
                  @if (ped.puedeEditar) {
                    <p-button icon="pi pi-copy" [text]="true" size="small" pTooltip="Duplicar línea" (onClick)="duplicarLinea(l)" />
                    <p-button icon="pi pi-pencil" [text]="true" size="small" pTooltip="Editar línea" (onClick)="abrirEditarLinea(l)" />
                    <p-button icon="pi pi-trash" [text]="true" severity="danger" size="small" pTooltip="Eliminar" (onClick)="eliminarLinea(l)" />
                  }
                </td>
              </tr>
            </ng-template>

            <ng-template #emptymessage>
              <tr>
                <td colspan="9" class="text-center py-8 text-surface-400">
                  Este pedido todavía no tiene líneas. Usa los botones superiores (+ Accesorio, + Barra, + Vidrio, + Chapa) para añadir material.
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>
      }
    </div>

    <!-- Modal Alta / Edición de Línea -->
    <p-dialog
      [header]="editingLineaId ? 'Editar Línea' : 'Añadir Línea al Pedido'"
      [(visible)]="dlgLinea"
      [modal]="true"
      [style]="{ width: '44rem', maxWidth: '96vw' }"
    >
      <div class="space-y-4 pt-2">
        <!-- Familia -->
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Familia de material *</label>
            <p-select
              [options]="familias()"
              [(ngModel)]="lineaForm.familiaMaterialId"
              optionLabel="nombre"
              optionValue="id"
              placeholder="Selecciona familia..."
              [filter]="true"
              (onChange)="onFamiliaChange()"
              class="w-full"
            />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Referencia (opcional)</label>
            <input pInputText type="text" [(ngModel)]="lineaForm.referencia" placeholder="Ej. COR-70-M01" class="w-full" />
          </div>
        </div>

        <!-- Descripción -->
        <div>
          <label class="block text-xs font-medium text-surface-500 mb-1">
            Descripción *
            @if (selectedFamilia()?.tipoComportamiento === TIPO.Vidrio) {
              <span class="text-surface-400 font-normal">(ej. 4/16/4 Bajo Emisivo Argón)</span>
            }
          </label>
          <input pInputText type="text" [(ngModel)]="lineaForm.descripcion" placeholder="Descripción clara para taller y proveedor" class="w-full" />
        </div>

        <!-- Cantidad, Unidad y Material -->
        <div class="grid grid-cols-2 sm:grid-cols-3 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Cantidad *</label>
            <p-inputNumber [(ngModel)]="lineaForm.cantidad" [min]="0.001" [maxFractionDigits]="3" class="w-full" inputStyleClass="w-full" />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Unidad</label>
            <input pInputText type="text" [(ngModel)]="lineaForm.unidad" class="w-full" />
          </div>
          @if (selectedFamilia()?.tipoComportamiento === TIPO.Barra || selectedFamilia()?.tipoComportamiento === TIPO.Chapa) {
            <div>
              <label class="block text-xs font-medium text-surface-500 mb-1">Material *</label>
              <input pInputText type="text" [(ngModel)]="lineaForm.material" placeholder="Aluminio, Hierro, PVC..." class="w-full" />
            </div>
          }
        </div>

        <!-- Campos específicos BARRA -->
        @if (selectedFamilia()?.tipoComportamiento === TIPO.Barra) {
          <div class="p-3 rounded-lg bg-blue-50/70 dark:bg-blue-950/30 border border-blue-200 dark:border-blue-800 space-y-2">
            <div class="flex items-center justify-between flex-wrap gap-2">
              <label class="text-xs font-semibold text-blue-800 dark:text-blue-200">Largo de barra (mm) *</label>
              <div class="flex gap-1.5">
                @for (preset of [3000, 5800, 6000, 6500]; track preset) {
                  <button
                    type="button"
                    (click)="lineaForm.largoMm = preset"
                    class="text-[11px] font-mono px-2 py-0.5 rounded border border-blue-300 bg-white dark:bg-surface-900 hover:bg-blue-100"
                  >
                    {{ preset }} mm
                  </button>
                }
              </div>
            </div>
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3 items-center">
              <p-inputNumber [(ngModel)]="lineaForm.largoMm" [min]="1" suffix=" mm" class="w-full" inputStyleClass="w-full" />
              <div class="text-sm font-mono font-semibold text-blue-700 dark:text-blue-300">
                Total: {{ previewMl() | number:'1.2-3' }} ml
              </div>
            </div>
          </div>
        }

        <!-- Campos específicos VIDRIO / CHAPA -->
        @if (selectedFamilia()?.tipoComportamiento === TIPO.Vidrio || selectedFamilia()?.tipoComportamiento === TIPO.Chapa) {
          <div class="p-3 rounded-lg bg-teal-50/70 dark:bg-teal-950/30 border border-teal-200 dark:border-teal-800 space-y-3">
            <div class="grid grid-cols-2 sm:grid-cols-3 gap-3">
              <div>
                <label class="block text-xs font-semibold text-teal-800 dark:text-teal-200 mb-1">Ancho (mm) *</label>
                <p-inputNumber [(ngModel)]="lineaForm.anchoMm" [min]="1" suffix=" mm" class="w-full" inputStyleClass="w-full" />
              </div>
              <div>
                <label class="block text-xs font-semibold text-teal-800 dark:text-teal-200 mb-1">Alto / Largo (mm) *</label>
                <p-inputNumber [(ngModel)]="lineaForm.altoMm" [min]="1" suffix=" mm" class="w-full" inputStyleClass="w-full" />
              </div>
              <div>
                <label class="block text-xs font-semibold text-teal-800 dark:text-teal-200 mb-1">
                  Espesor (mm) {{ selectedFamilia()?.tipoComportamiento === TIPO.Chapa ? '*' : '(opcional)' }}
                </label>
                <p-inputNumber [(ngModel)]="lineaForm.espesorMm" [min]="0.1" [maxFractionDigits]="2" suffix=" mm" class="w-full" inputStyleClass="w-full" />
              </div>
            </div>

            <div class="flex items-center justify-between flex-wrap gap-2 text-xs">
              <div class="flex items-center gap-2">
                <p-checkbox [(ngModel)]="lineaForm.tieneFormaEspecial" [binary]="true" inputId="chkForma" />
                <label for="chkForma" class="font-medium cursor-pointer">Tiene forma especial (trapecio, escote, plegado, DXF)</label>
              </div>
              <span class="font-mono font-semibold text-teal-700 dark:text-teal-300">
                {{ previewM2Ud() | number:'1.2-4' }} m²/ud · Total: {{ previewM2Total() | number:'1.2-3' }} m²
              </span>
            </div>
          </div>
        }

        <!-- Acabado (y soporte Bicolor Exterior / Interior) -->
        @if (selectedFamilia()?.permiteAcabado) {
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label class="block text-xs font-medium text-surface-500 mb-1">
                {{ selectedFamilia()?.permiteBicolor ? 'Acabado Exterior / Único' : 'Acabado' }}
              </label>
              <p-select
                [options]="acabados()"
                [(ngModel)]="lineaForm.acabadoId"
                optionLabel="nombre"
                optionValue="id"
                placeholder="Seleccionar acabado..."
                [showClear]="true"
                [filter]="true"
                class="w-full"
              />
            </div>

            @if (selectedFamilia()?.permiteBicolor) {
              <div>
                <label class="block text-xs font-medium text-surface-500 mb-1">Acabado Interior (si es bicolor)</label>
                <p-select
                  [options]="acabados()"
                  [(ngModel)]="lineaForm.acabadoInteriorId"
                  optionLabel="nombre"
                  optionValue="id"
                  placeholder="Igual que exterior (monocolor)"
                  [showClear]="true"
                  [filter]="true"
                  class="w-full"
                />
              </div>
            }
          </div>
        }

        <!-- Precio y unidad de precio -->
        <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Precio unitario (opcional)</label>
            <p-inputNumber [(ngModel)]="lineaForm.precioUnitario" [min]="0" [maxFractionDigits]="2" suffix=" €" class="w-full" inputStyleClass="w-full" />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Facturación por</label>
            <p-select
              [options]="unidadPrecioOptions"
              [(ngModel)]="lineaForm.unidadPrecio"
              optionLabel="label"
              optionValue="value"
              class="w-full"
            />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Peso unitario kg (opcional)</label>
            <p-inputNumber [(ngModel)]="lineaForm.pesoUnitarioKg" [min]="0" [maxFractionDigits]="3" suffix=" kg" class="w-full" inputStyleClass="w-full" />
          </div>
        </div>

        <!-- Observaciones -->
        <div>
          <label class="block text-xs font-medium text-surface-500 mb-1">Observaciones de línea</label>
          <textarea
            pTextarea
            rows="2"
            [(ngModel)]="lineaForm.observaciones"
            placeholder="Cantos pulidos, templado, plegado, corte a medida..."
            class="w-full"
          ></textarea>
        </div>
      </div>

      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="dlgLinea = false" />
        <p-button label="Guardar línea" icon="pi pi-check" [loading]="savingLinea()" (onClick)="guardarLinea()" />
      </ng-template>
    </p-dialog>

    <!-- Modal Adjuntos de Forma (DXF / JPG / PNG / PDF) -->
    <p-dialog
      header="Formas y Planos Adjuntos"
      [(visible)]="dlgAdjuntos"
      [modal]="true"
      [style]="{ width: '48rem', maxWidth: '96vw' }"
    >
      @if (lineaAdjuntos(); as l) {
        <div class="space-y-4 pt-1">
          <div class="text-sm text-surface-600 dark:text-surface-300">
            Línea: <strong>{{ l.descripcion }}</strong>
            @if (l.anchoMm && l.altoMm) {
              <span class="ml-2 font-mono text-xs bg-surface-100 dark:bg-surface-800 px-2 py-0.5 rounded">
                {{ l.anchoMm }} × {{ l.altoMm }} mm
              </span>
            }
          </div>

          <!-- Formulario subida -->
          @if (pedido()?.puedeEditar) {
            <div class="p-3.5 rounded-xl border border-dashed border-surface-300 dark:border-surface-600 bg-surface-50 dark:bg-surface-800/40 space-y-3">
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label class="block text-xs font-medium mb-1">Archivo (DXF, JPG, PNG, PDF, SVG)</label>
                  <input
                    type="file"
                    accept=".dxf,.jpg,.jpeg,.png,.webp,.pdf,.svg"
                    (change)="onFileSelected($event)"
                    class="block w-full text-xs text-surface-600 file:mr-2 file:py-1.5 file:px-3 file:rounded file:border-0 file:bg-primary-50 file:text-primary-700 hover:file:bg-primary-100"
                  />
                </div>
                <div>
                  <label class="block text-xs font-medium mb-1">Referencia de cara (evita fabricación en espejo)</label>
                  <p-select
                    [options]="referenciaCaraOptions"
                    [(ngModel)]="adjuntoReferenciaCara"
                    placeholder="Selecciona referencia..."
                    [editable]="true"
                    class="w-full"
                  />
                </div>
              </div>

              <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
                <input
                  pInputText
                  type="text"
                  [(ngModel)]="adjuntoObservaciones"
                  placeholder="Notas del croquis/plano (opcional)..."
                  class="flex-1"
                />
                <p-button
                  label="Subir adjunto"
                  icon="pi pi-upload"
                  size="small"
                  [disabled]="!selectedFile"
                  [loading]="uploadingAdjunto()"
                  (onClick)="subirAdjunto()"
                />
              </div>
            </div>
          }

          <!-- Lista de adjuntos existentes -->
          @if (l.adjuntos.length === 0) {
            <p class="text-center text-sm text-surface-400 py-6">
              No hay planos ni croquis adjuntos en esta línea.
            </p>
          } @else {
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              @for (adj of l.adjuntos; track adj.id) {
                <div class="border border-surface-200 dark:border-surface-700 rounded-xl p-3 space-y-2 bg-white dark:bg-surface-900">
                  <div class="flex items-start justify-between gap-2">
                    <div class="min-w-0">
                      <div class="font-medium text-sm truncate" [title]="adj.nombreArchivoOriginal">
                        {{ adj.nombreArchivoOriginal }}
                      </div>
                      @if (adj.referenciaCara) {
                        <span class="inline-block text-[11px] font-semibold px-1.5 py-0.5 rounded bg-amber-100 text-amber-800 mt-1">
                          {{ adj.referenciaCara }}
                        </span>
                      }
                    </div>
                    <div class="flex gap-1 shrink-0">
                      <p-button icon="pi pi-download" [text]="true" size="small" pTooltip="Descargar original" (onClick)="descargarAdjunto(l, adj)" />
                      @if (pedido()?.puedeEditar) {
                        <p-button icon="pi pi-trash" [text]="true" severity="danger" size="small" (onClick)="eliminarAdjunto(l, adj)" />
                      }
                    </div>
                  </div>

                  @if (adj.svgLimpio) {
                    <div
                      class="w-full h-44 bg-surface-50 dark:bg-surface-950 rounded-lg border border-surface-200 dark:border-surface-800 p-2 flex items-center justify-center overflow-hidden"
                      [innerHTML]="safeSvg(adj.svgLimpio)"
                    ></div>
                  }

                  @if (adj.observaciones) {
                    <p class="text-xs text-surface-500">{{ adj.observaciones }}</p>
                  }
                </div>
              }
            </div>
          }
        </div>
      }
    </p-dialog>
  `,
})
export class PedidoDetailComponent implements OnInit {
  auth = inject(AuthService);
  private route = inject(ActivatedRoute);
  private pedidosSvc = inject(PedidosService);
  private obrasSvc = inject(ObrasService);
  private proveedoresSvc = inject(ProveedoresService);
  private familiasSvc = inject(FamiliasMaterialService);
  private acabadosSvc = inject(AcabadosService);
  private sanitizer = inject(DomSanitizer);
  private msg = inject(MessageService);
  private confirm = inject(ConfirmationService);

  readonly TIPO = TIPO_LINEA_PEDIDO;
  readonly ESTADO = ESTADO_PEDIDO;

  pedidoId = '';
  pedido = signal<PedidoDetailDto | null>(null);
  obras = signal<ObraListDto[]>([]);
  proveedores = signal<ProveedorDto[]>([]);
  familias = signal<FamiliaMaterialDto[]>([]);
  acabados = signal<AcabadoDto[]>([]);

  loading = signal(false);
  savingHeader = signal(false);
  savingLinea = signal(false);
  uploadingAdjunto = signal(false);

  headerForm = {
    obraId: null as string | null,
    proveedorId: null as string | null,
    fechaPedido: '',
    fechaEntregaPrevista: '',
    direccionEntrega: '',
    referenciaProveedor: '',
    observaciones: '',
  };

  // Modal línea
  dlgLinea = false;
  editingLineaId: string | null = null;
  lineaForm: SaveLineaPedidoRequest = this.emptyLineaForm();

  // Modal adjuntos
  dlgAdjuntos = false;
  lineaAdjuntos = signal<LineaPedidoDto | null>(null);
  selectedFile: File | null = null;
  adjuntoReferenciaCara = 'Vista desde Exterior';
  adjuntoObservaciones = '';

  referenciaCaraOptions = [
    'Vista desde Exterior',
    'Vista desde Interior',
    'Cara vista / lacada exterior',
    'Cara vista / lacada interior',
    'Sin especificar',
  ];

  unidadPrecioOptions = [
    { label: '€/ud', value: UNIDAD_PRECIO_PEDIDO.PorUnidad },
    { label: '€/ml', value: UNIDAD_PRECIO_PEDIDO.PorMetroLineal },
    { label: '€/m²', value: UNIDAD_PRECIO_PEDIDO.PorMetroCuadrado },
    { label: '€/kg', value: UNIDAD_PRECIO_PEDIDO.PorKg },
  ];

  totalMlBarras = computed(() =>
    (this.pedido()?.lineas ?? []).reduce((sum, l) => sum + (l.metrosLinealesTotales ?? 0), 0)
  );

  totalM2Superficie = computed(() =>
    (this.pedido()?.lineas ?? []).reduce((sum, l) => sum + (l.metrosCuadradosTotales ?? 0), 0)
  );

  selectedFamilia(): FamiliaMaterialDto | undefined {
    return this.familias().find((f) => f.id === this.lineaForm.familiaMaterialId);
  }

  previewMl(): number {
    if (!this.lineaForm.largoMm || !this.lineaForm.cantidad) return 0;
    return (this.lineaForm.cantidad * this.lineaForm.largoMm) / 1000;
  }

  previewM2Ud(): number {
    if (!this.lineaForm.anchoMm || !this.lineaForm.altoMm) return 0;
    return (this.lineaForm.anchoMm / 1000) * (this.lineaForm.altoMm / 1000);
  }

  previewM2Total(): number {
    return this.previewM2Ud() * (this.lineaForm.cantidad || 0);
  }

  ngOnInit(): void {
    this.pedidoId = this.route.snapshot.paramMap.get('id')!;
    this.obrasSvc.getAll().subscribe((o) => this.obras.set(o));
    this.proveedoresSvc.getAll().subscribe((p) => this.proveedores.set(p));
    this.familiasSvc.getAll(true).subscribe((f) => this.familias.set(f));
    this.acabadosSvc.getAll(true).subscribe((a) => this.acabados.set(a));
    this.cargarPedido();
  }

  cargarPedido(): void {
    this.loading.set(true);
    this.pedidosSvc.getById(this.pedidoId).subscribe({
      next: (p) => {
        this.pedido.set(p);
        this.headerForm = {
          obraId: p.obraId ?? null,
          proveedorId: p.proveedorId ?? null,
          fechaPedido: p.fechaPedido ? p.fechaPedido.slice(0, 10) : '',
          fechaEntregaPrevista: p.fechaEntregaPrevista ? p.fechaEntregaPrevista.slice(0, 10) : '',
          direccionEntrega: p.direccionEntrega ?? '',
          referenciaProveedor: p.referenciaProveedor ?? '',
          observaciones: p.observaciones ?? '',
        };
        if (this.lineaAdjuntos()) {
          const updated = p.lineas.find((l) => l.id === this.lineaAdjuntos()!.id) ?? null;
          this.lineaAdjuntos.set(updated);
        }
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.msg.add({ severity: 'error', summary: 'Error', detail: 'No se pudo cargar el pedido.' });
      },
    });
  }

  guardarCabecera(): void {
    if (!this.pedido()) return;
    this.savingHeader.set(true);
    this.pedidosSvc
      .update(this.pedidoId, {
        id: this.pedidoId,
        obraId: this.headerForm.obraId ?? null,
        proveedorId: this.headerForm.proveedorId ?? null,
        fechaPedido: this.headerForm.fechaPedido,
        fechaEntregaPrevista: this.headerForm.fechaEntregaPrevista || null,
        direccionEntrega: this.headerForm.direccionEntrega || null,
        referenciaProveedor: this.headerForm.referenciaProveedor || null,
        observaciones: this.headerForm.observaciones || null,
      })
      .subscribe({
        next: (p) => {
          this.pedido.set(p);
          this.savingHeader.set(false);
          this.msg.add({ severity: 'success', summary: 'Guardado', detail: 'Cabecera actualizada.' });
        },
        error: (err) => {
          this.savingHeader.set(false);
          this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'Error al guardar.' });
        },
      });
  }

  cambiarEstado(nuevoEstado: EstadoPedido): void {
    this.pedidosSvc.cambiarEstado(this.pedidoId, nuevoEstado).subscribe({
      next: (p) => {
        this.pedido.set(p);
        this.msg.add({ severity: 'success', summary: 'Estado actualizado', detail: `Pedido en estado ${p.estadoNombre}.` });
      },
      error: (err) => {
        this.msg.add({ severity: 'error', summary: 'No permitido', detail: err?.error?.message || 'No se pudo cambiar el estado.' });
      },
    });
  }

  abrirNuevaLinea(tipoPreferido: TipoLineaPedido): void {
    this.editingLineaId = null;
    this.lineaForm = this.emptyLineaForm();
    const fam = this.familias().find((f) => f.tipoComportamiento === tipoPreferido) ?? this.familias()[0];
    if (fam) {
      this.lineaForm.familiaMaterialId = fam.id;
      this.onFamiliaChange();
    }
    this.dlgLinea = true;
  }

  abrirEditarLinea(l: LineaPedidoDto): void {
    this.editingLineaId = l.id;
    this.lineaForm = {
      familiaMaterialId: l.familiaMaterialId,
      descripcion: l.descripcion,
      cantidad: l.cantidad,
      unidad: l.unidad,
      articuloCatalogoId: l.articuloCatalogoId ?? null,
      referencia: l.referencia ?? null,
      material: l.material ?? null,
      acabadoId: l.acabadoId ?? null,
      acabadoTexto: l.acabadoTexto ?? null,
      acabadoInteriorId: l.acabadoInteriorId ?? null,
      acabadoInteriorTexto: l.acabadoInteriorTexto ?? null,
      largoMm: l.largoMm ?? null,
      anchoMm: l.anchoMm ?? null,
      altoMm: l.altoMm ?? null,
      espesorMm: l.espesorMm ?? null,
      pesoUnitarioKg: l.pesoUnitarioKg ?? null,
      pesoTotalKg: l.pesoTotalKg ?? null,
      precioUnitario: l.precioUnitario ?? null,
      unidadPrecio: l.unidadPrecio,
      lineaPartidaId: l.lineaPartidaId ?? null,
      tieneFormaEspecial: l.tieneFormaEspecial,
      formaTipo: l.formaTipo ?? null,
      observaciones: l.observaciones ?? null,
      orden: l.orden,
    };
    this.dlgLinea = true;
  }

  onFamiliaChange(): void {
    const fam = this.selectedFamilia();
    if (!fam) return;
    if (!this.editingLineaId) {
      this.lineaForm.unidad = fam.unidadDefecto;
      this.lineaForm.unidadPrecio = fam.unidadPrecioDefecto;
      this.lineaForm.material = fam.materialDefecto ?? null;
      if (fam.tipoComportamiento === TIPO_LINEA_PEDIDO.Barra && !this.lineaForm.largoMm) {
        this.lineaForm.largoMm = 6500;
      }
    }
  }

  guardarLinea(): void {
    if (!this.lineaForm.familiaMaterialId || !this.lineaForm.descripcion?.trim()) {
      this.msg.add({ severity: 'warn', summary: 'Faltan datos', detail: 'Indica familia y descripción.' });
      return;
    }

    // Limpiamos textos de acabado para que el backend use el nombre del AcabadoId seleccionado
    const payload: SaveLineaPedidoRequest = {
      ...this.lineaForm,
      acabadoTexto: this.lineaForm.acabadoId ? null : this.lineaForm.acabadoTexto,
      acabadoInteriorTexto: this.lineaForm.acabadoInteriorId ? null : this.lineaForm.acabadoInteriorTexto,
    };

    this.savingLinea.set(true);
    const req$ = this.editingLineaId
      ? this.pedidosSvc.updateLinea(this.pedidoId, this.editingLineaId, payload)
      : this.pedidosSvc.addLinea(this.pedidoId, payload);

    req$.subscribe({
      next: () => {
        this.savingLinea.set(false);
        this.dlgLinea = false;
        this.cargarPedido();
      },
      error: (err) => {
        this.savingLinea.set(false);
        const detail =
          err?.error?.errors?.[0]?.message ||
          err?.error?.message ||
          'No se pudo guardar la línea.';
        this.msg.add({ severity: 'error', summary: 'Validación', detail });
      },
    });
  }

  duplicarLinea(l: LineaPedidoDto): void {
    this.pedidosSvc.duplicarLinea(this.pedidoId, l.id).subscribe({
      next: () => {
        this.msg.add({ severity: 'success', summary: 'Duplicada', detail: 'Línea duplicada.' });
        this.cargarPedido();
      },
      error: (err) => {
        this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'Error al duplicar.' });
      },
    });
  }

  eliminarLinea(l: LineaPedidoDto): void {
    this.confirm.confirm({
      message: `¿Eliminar la línea "${l.descripcion}"?`,
      header: 'Eliminar línea',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Eliminar',
      rejectLabel: 'Cancelar',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => {
        this.pedidosSvc.deleteLinea(this.pedidoId, l.id).subscribe({
          next: () => this.cargarPedido(),
          error: (err) => {
            this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo eliminar.' });
          },
        });
      },
    });
  }

  // ─── Adjuntos y DXF ─────────────────────────────────────────────────────

  abrirAdjuntos(l: LineaPedidoDto): void {
    this.lineaAdjuntos.set(l);
    this.selectedFile = null;
    this.adjuntoObservaciones = '';
    this.adjuntoReferenciaCara = 'Vista desde Exterior';
    this.dlgAdjuntos = true;
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.selectedFile = input.files?.[0] ?? null;
  }

  subirAdjunto(): void {
    const linea = this.lineaAdjuntos();
    if (!linea || !this.selectedFile) return;

    this.uploadingAdjunto.set(true);
    this.pedidosSvc
      .uploadAdjunto(
        this.pedidoId,
        linea.id,
        this.selectedFile,
        this.adjuntoReferenciaCara,
        this.adjuntoObservaciones,
        true
      )
      .subscribe({
        next: (res) => {
          this.uploadingAdjunto.set(false);
          this.selectedFile = null;
          this.adjuntoObservaciones = '';
          const extra =
            res.dxfAnchoMm && res.dxfAltoMm
              ? ` Medidas DXF detectadas: ${res.dxfAnchoMm} × ${res.dxfAltoMm} mm.`
              : '';
          this.msg.add({ severity: 'success', summary: 'Adjunto guardado', detail: `Plano subido correctamente.${extra}` });
          this.cargarPedido();
        },
        error: (err) => {
          this.uploadingAdjunto.set(false);
          this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo subir el archivo.' });
        },
      });
  }

  descargarAdjunto(l: LineaPedidoDto, adj: AdjuntoLineaPedidoDto): void {
    this.pedidosSvc.downloadAdjuntoBlob(this.pedidoId, l.id, adj.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = adj.nombreArchivoOriginal;
        a.click();
        URL.revokeObjectURL(url);
      },
      error: () => {
        this.msg.add({ severity: 'error', summary: 'Error', detail: 'No se pudo descargar el archivo.' });
      },
    });
  }

  eliminarAdjunto(l: LineaPedidoDto, adj: AdjuntoLineaPedidoDto): void {
    this.pedidosSvc.deleteAdjunto(this.pedidoId, l.id, adj.id).subscribe({
      next: () => {
        this.msg.add({ severity: 'info', summary: 'Eliminado', detail: 'Adjunto eliminado.' });
        this.cargarPedido();
      },
      error: (err) => {
        this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo eliminar.' });
      },
    });
  }

  safeSvg(svg: string): SafeHtml {
    return this.sanitizer.bypassSecurityTrustHtml(svg);
  }

  estadoSeverity(estado: EstadoPedido): 'secondary' | 'info' | 'warn' | 'success' | 'danger' {
    switch (estado) {
      case ESTADO_PEDIDO.Borrador:
        return 'secondary';
      case ESTADO_PEDIDO.Enviado:
        return 'info';
      case ESTADO_PEDIDO.RecibidoParcial:
        return 'warn';
      case ESTADO_PEDIDO.Recibido:
        return 'success';
      case ESTADO_PEDIDO.Cancelado:
        return 'danger';
      default:
        return 'secondary';
    }
  }

  tipoBadgeClass(tipo: TipoLineaPedido): string {
    switch (tipo) {
      case TIPO_LINEA_PEDIDO.Accesorio:
        return 'bg-slate-100 text-slate-700 dark:bg-slate-800 dark:text-slate-200';
      case TIPO_LINEA_PEDIDO.Barra:
        return 'bg-blue-100 text-blue-700 dark:bg-blue-950 dark:text-blue-300';
      case TIPO_LINEA_PEDIDO.Vidrio:
        return 'bg-teal-100 text-teal-700 dark:bg-teal-950 dark:text-teal-300';
      case TIPO_LINEA_PEDIDO.Chapa:
        return 'bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300';
      default:
        return 'bg-surface-100 text-surface-600 dark:bg-surface-800 dark:text-surface-300';
    }
  }

  private emptyLineaForm(): SaveLineaPedidoRequest {
    return {
      familiaMaterialId: '',
      descripcion: '',
      cantidad: 1,
      unidad: 'ud',
      referencia: null,
      material: null,
      acabadoId: null,
      acabadoTexto: null,
      acabadoInteriorId: null,
      acabadoInteriorTexto: null,
      largoMm: null,
      anchoMm: null,
      altoMm: null,
      espesorMm: null,
      pesoUnitarioKg: null,
      pesoTotalKg: null,
      precioUnitario: null,
      unidadPrecio: UNIDAD_PRECIO_PEDIDO.PorUnidad,
      tieneFormaEspecial: false,
      formaTipo: null,
      observaciones: null,
    };
  }
}
