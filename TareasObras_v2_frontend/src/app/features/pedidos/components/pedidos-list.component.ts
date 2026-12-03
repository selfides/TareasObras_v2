import { Component, Input, OnChanges, OnInit, SimpleChanges, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { TooltipModule } from 'primeng/tooltip';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { AuthService } from '../../../core/auth/auth.service';
import { ObrasService } from '../../../core/services/obras.service';
import { ProveedoresService } from '../../../core/services/proveedores.service';
import { PedidosService } from '../../../core/services/pedidos.service';
import { ObraListDto, ProveedorDto } from '../../../core/models';
import {
  CreatePedidoRequest,
  ESTADO_PEDIDO,
  EstadoPedido,
  PedidoListDto,
} from '../../../core/models/pedidos.models';

@Component({
  selector: 'app-pedidos-list',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterLink,
    ButtonModule,
    DialogModule,
    InputTextModule,
    SelectModule,
    TableModule,
    TagModule,
    TextareaModule,
    ToastModule,
    TooltipModule,
    ConfirmDialogModule,
  ],
  providers: [MessageService, ConfirmationService],
  template: `
    <p-toast />
    <p-confirmDialog />

    <div class="space-y-5">
      <!-- Header -->
      <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 *ngIf="!obraId" class="text-2xl font-bold text-surface-900 dark:text-surface-50">
            Pedidos a Proveedor
          </h1>
          <h2 *ngIf="obraId" class="text-lg font-semibold text-surface-900 dark:text-surface-50">
            Pedidos de la Obra
          </h2>
          <p class="text-sm text-surface-500 mt-0.5">
            Gestión de accesorios, barras, vidrios, chapas y solicitudes de taller/stock.
          </p>
        </div>

        <p-button
          [label]="auth.isSupervisor() ? 'Nuevo pedido' : 'Solicitar pedido (Borrador)'"
          icon="pi pi-plus"
          (onClick)="abrirNuevoPedido()"
        />
      </div>

      <!-- KPIs (solo vista global) -->
      @if (!obraId) {
        <div class="grid grid-cols-2 lg:grid-cols-4 gap-4">
          <div class="bg-white dark:bg-surface-900 rounded-xl p-4 border border-surface-200 dark:border-surface-700">
            <p class="text-xs text-surface-500">Borradores</p>
            <p class="text-2xl font-bold text-surface-700 dark:text-surface-200 mt-1">{{ kpiBorradores() }}</p>
          </div>
          <div class="bg-white dark:bg-surface-900 rounded-xl p-4 border border-surface-200 dark:border-surface-700">
            <p class="text-xs text-surface-500">Enviados / En tránsito</p>
            <p class="text-2xl font-bold text-blue-600 mt-1">{{ kpiEnviados() }}</p>
          </div>
          <div class="bg-white dark:bg-surface-900 rounded-xl p-4 border border-surface-200 dark:border-surface-700">
            <p class="text-xs text-surface-500">Recepción parcial</p>
            <p class="text-2xl font-bold text-amber-600 mt-1">{{ kpiParciales() }}</p>
          </div>
          <div class="bg-white dark:bg-surface-900 rounded-xl p-4 border border-surface-200 dark:border-surface-700">
            <p class="text-xs text-surface-500">Retrasados</p>
            <p class="text-2xl font-bold mt-1" [class]="kpiRetrasados() > 0 ? 'text-red-600' : 'text-green-600'">
              {{ kpiRetrasados() }}
            </p>
          </div>
        </div>
      }

      <!-- Filtros -->
      <div class="bg-white dark:bg-surface-900 rounded-xl p-4 border border-surface-200 dark:border-surface-700 flex flex-wrap gap-3 items-center">
        <input
          pInputText
          type="text"
          [(ngModel)]="filtroSearch"
          (keyup.enter)="cargarPedidos()"
          placeholder="Buscar por nº, obra, proveedor o material..."
          class="w-full sm:w-64"
        />

        @if (!obraId) {
          <p-select
            [options]="obraFilterOptions()"
            [(ngModel)]="filtroObra"
            optionLabel="label"
            optionValue="value"
            placeholder="Todas las obras / Stock"
            [showClear]="true"
            (onChange)="cargarPedidos()"
            class="w-full sm:w-56"
          />
        }

        <p-select
          [options]="proveedores()"
          [(ngModel)]="filtroProveedorId"
          optionLabel="nombre"
          optionValue="id"
          placeholder="Todos los proveedores"
          [showClear]="true"
          [filter]="true"
          (onChange)="cargarPedidos()"
          class="w-full sm:w-52"
        />

        <p-select
          [options]="estadoOptions"
          [(ngModel)]="filtroEstado"
          optionLabel="label"
          optionValue="value"
          placeholder="Todos los estados"
          [showClear]="true"
          (onChange)="cargarPedidos()"
          class="w-full sm:w-44"
        />

        <p-button icon="pi pi-search" label="Filtrar" severity="secondary" [outlined]="true" (onClick)="cargarPedidos()" />
      </div>

      <!-- Tabla de Pedidos -->
      <div class="bg-white dark:bg-surface-900 rounded-xl border border-surface-200 dark:border-surface-700 overflow-hidden">
        <p-table
          [value]="pedidos()"
          [loading]="loading()"
          [paginator]="true"
          [rows]="15"
          styleClass="p-datatable-sm"
          responsiveLayout="scroll"
        >
          <ng-template #header>
            <tr>
              <th>Nº Pedido</th>
              @if (!obraId) {
                <th>Obra / Destino</th>
              }
              <th>Proveedor</th>
              <th>Fecha</th>
              <th>Prevista</th>
              <th class="text-center">Líneas</th>
              <th class="text-right">Importe est.</th>
              <th>Estado</th>
              <th class="text-right">Acciones</th>
            </tr>
          </ng-template>

          <ng-template #body let-p>
            <tr class="hover:bg-surface-50 dark:hover:bg-surface-800/40">
              <td>
                <a
                  [routerLink]="['/pedidos', p.id]"
                  class="font-mono font-semibold text-primary-600 hover:underline"
                >
                  {{ p.numero }}
                </a>
                @if (p.estaRetrasado) {
                  <span class="ml-2 text-[10px] font-semibold px-1.5 py-0.5 rounded bg-red-100 text-red-700">
                    RETRASADO
                  </span>
                }
              </td>

              @if (!obraId) {
                <td>
                  @if (p.obraId) {
                    <span class="font-mono text-xs text-surface-500 mr-1">{{ p.obraCodigo }}</span>
                    <span class="text-sm font-medium">{{ p.obraNombre }}</span>
                  } @else {
                    <span class="inline-flex items-center gap-1 text-xs font-medium px-2 py-0.5 rounded-full bg-indigo-100 text-indigo-700 dark:bg-indigo-950 dark:text-indigo-300">
                      <i class="pi pi-warehouse text-[10px]"></i> Stock / Taller
                    </span>
                  }
                </td>
              }

              <td>
                <span class="text-sm" [class.text-surface-400]="!p.proveedorNombre">
                  {{ p.proveedorNombre || 'Sin asignar' }}
                </span>
              </td>

              <td class="text-sm">{{ p.fechaPedido | date:'dd/MM/yyyy' }}</td>

              <td class="text-sm">
                @if (p.fechaEntregaPrevista) {
                  <span [class.text-red-600]="p.estaRetrasado" [class.font-semibold]="p.estaRetrasado">
                    {{ p.fechaEntregaPrevista | date:'dd/MM/yyyy' }}
                  </span>
                } @else {
                  <span class="text-surface-400">—</span>
                }
              </td>

              <td class="text-center font-medium">{{ p.totalLineas }}</td>

              <td class="text-right font-mono text-sm">
                {{ p.totalEstimado | number:'1.2-2' }} €
              </td>

              <td>
                <p-tag [value]="p.estadoNombre" [severity]="estadoSeverity(p.estado)" />
              </td>

              <td class="text-right whitespace-nowrap">
                <a [routerLink]="['/pedidos', p.id]">
                  <p-button icon="pi pi-pencil" [text]="true" size="small" pTooltip="Abrir pedido" />
                </a>
                @if (puedeEliminar(p)) {
                  <p-button
                    icon="pi pi-trash"
                    [text]="true"
                    severity="danger"
                    size="small"
                    (onClick)="confirmarEliminar(p)"
                  />
                }
              </td>
            </tr>
          </ng-template>

          <ng-template #emptymessage>
            <tr>
              <td [attr.colspan]="obraId ? 8 : 9" class="text-center py-8 text-surface-400">
                No hay pedidos que coincidan con el filtro actual.
              </td>
            </tr>
          </ng-template>
        </p-table>
      </div>
    </div>

    <!-- Modal Nuevo Pedido -->
    <p-dialog
      header="Nuevo Pedido"
      [(visible)]="dlgNuevo"
      [modal]="true"
      [style]="{ width: '34rem', maxWidth: '95vw' }"
    >
      <div class="space-y-4 pt-2">
        @if (!obraId) {
          <div>
            <label class="block text-sm font-medium mb-1">Obra (dejar vacío para Stock / Taller)</label>
            <p-select
              [options]="obras()"
              [(ngModel)]="nuevoForm.obraId"
              optionLabel="nombre"
              optionValue="id"
              placeholder="Stock / Taller (sin obra)"
              [showClear]="true"
              [filter]="true"
              class="w-full"
            />
          </div>
        }

        <div>
          <label class="block text-sm font-medium mb-1">Proveedor (opcional en borrador)</label>
          <p-select
            [options]="proveedores()"
            [(ngModel)]="nuevoForm.proveedorId"
            optionLabel="nombre"
            optionValue="id"
            placeholder="Seleccionar proveedor..."
            [showClear]="true"
            [filter]="true"
            class="w-full"
          />
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-sm font-medium mb-1">Fecha pedido</label>
            <input pInputText type="date" [(ngModel)]="nuevoForm.fechaPedido" class="w-full" />
          </div>
          <div>
            <label class="block text-sm font-medium mb-1">Entrega prevista</label>
            <input pInputText type="date" [(ngModel)]="nuevoForm.fechaEntregaPrevista" class="w-full" />
          </div>
        </div>

        <div>
          <label class="block text-sm font-medium mb-1">Dirección de entrega</label>
          <input
            pInputText
            type="text"
            [(ngModel)]="nuevoForm.direccionEntrega"
            placeholder="Por defecto dirección de la obra o taller"
            class="w-full"
          />
        </div>

        <div>
          <label class="block text-sm font-medium mb-1">Observaciones</label>
          <textarea
            pTextarea
            rows="2"
            [(ngModel)]="nuevoForm.observaciones"
            placeholder="Notas para taller o proveedor..."
            class="w-full"
          ></textarea>
        </div>
      </div>

      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="dlgNuevo = false" />
        <p-button
          label="Crear y añadir líneas"
          icon="pi pi-arrow-right"
          [loading]="saving()"
          (onClick)="crearPedido()"
        />
      </ng-template>
    </p-dialog>
  `,
})
export class PedidosListComponent implements OnInit, OnChanges {
  @Input() obraId?: string;

  auth = inject(AuthService);
  private pedidosSvc = inject(PedidosService);
  private obrasSvc = inject(ObrasService);
  private proveedoresSvc = inject(ProveedoresService);
  private router = inject(Router);
  private msg = inject(MessageService);
  private confirm = inject(ConfirmationService);

  pedidos = signal<PedidoListDto[]>([]);
  obras = signal<ObraListDto[]>([]);
  proveedores = signal<ProveedorDto[]>([]);
  loading = signal(false);
  saving = signal(false);

  filtroSearch = '';
  filtroObra: string | null = null;
  filtroProveedorId: string | null = null;
  filtroEstado: EstadoPedido | null = null;

  dlgNuevo = false;
  nuevoForm: {
    obraId: string | null;
    proveedorId: string | null;
    fechaPedido: string;
    fechaEntregaPrevista: string;
    direccionEntrega: string;
    observaciones: string;
  } = this.emptyForm();

  estadoOptions = [
    { label: 'Borrador', value: ESTADO_PEDIDO.Borrador },
    { label: 'Enviado', value: ESTADO_PEDIDO.Enviado },
    { label: 'Recibido parcial', value: ESTADO_PEDIDO.RecibidoParcial },
    { label: 'Recibido', value: ESTADO_PEDIDO.Recibido },
    { label: 'Cancelado', value: ESTADO_PEDIDO.Cancelado },
  ];

  obraFilterOptions = computed(() => [
    { label: 'Stock / Taller (sin obra)', value: '__STOCK__' },
    ...this.obras().map((o) => ({ label: `${o.codigo} - ${o.nombre}`, value: o.id })),
  ]);

  kpiBorradores = computed(() => this.pedidos().filter((p) => p.estado === ESTADO_PEDIDO.Borrador).length);
  kpiEnviados = computed(() => this.pedidos().filter((p) => p.estado === ESTADO_PEDIDO.Enviado).length);
  kpiParciales = computed(() => this.pedidos().filter((p) => p.estado === ESTADO_PEDIDO.RecibidoParcial).length);
  kpiRetrasados = computed(() => this.pedidos().filter((p) => p.estaRetrasado).length);

  ngOnInit(): void {
    this.proveedoresSvc.getAll().subscribe((p) => this.proveedores.set(p));
    if (!this.obraId) {
      this.obrasSvc.getAll().subscribe((o) => this.obras.set(o));
    }
    this.cargarPedidos();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['obraId'] && !changes['obraId'].firstChange) {
      this.cargarPedidos();
    }
  }

  cargarPedidos(): void {
    this.loading.set(true);
    const soloStock = !this.obraId && this.filtroObra === '__STOCK__';
    const effectiveObraId = this.obraId ?? (soloStock ? null : this.filtroObra);

    this.pedidosSvc
      .getAll({
        obraId: effectiveObraId,
        soloStock,
        proveedorId: this.filtroProveedorId,
        estado: this.filtroEstado,
        search: this.filtroSearch,
      })
      .subscribe({
        next: (data) => {
          this.pedidos.set(data);
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          this.msg.add({ severity: 'error', summary: 'Error', detail: 'No se pudieron cargar los pedidos.' });
        },
      });
  }

  abrirNuevoPedido(): void {
    this.nuevoForm = this.emptyForm();
    if (this.obraId) this.nuevoForm.obraId = this.obraId;
    this.dlgNuevo = true;
  }

  crearPedido(): void {
    this.saving.set(true);
    const req: CreatePedidoRequest = {
      obraId: this.obraId ?? this.nuevoForm.obraId ?? null,
      proveedorId: this.nuevoForm.proveedorId ?? null,
      fechaPedido: this.nuevoForm.fechaPedido || null,
      fechaEntregaPrevista: this.nuevoForm.fechaEntregaPrevista || null,
      direccionEntrega: this.nuevoForm.direccionEntrega || null,
      observaciones: this.nuevoForm.observaciones || null,
    };

    this.pedidosSvc.create(req).subscribe({
      next: (created) => {
        this.saving.set(false);
        this.dlgNuevo = false;
        this.router.navigate(['/pedidos', created.id]);
      },
      error: (err) => {
        this.saving.set(false);
        this.msg.add({
          severity: 'error',
          summary: 'Error',
          detail: err?.error?.message || 'No se pudo crear el pedido.',
        });
      },
    });
  }

  puedeEliminar(p: PedidoListDto): boolean {
    if (this.auth.isSupervisor()) {
      return p.estado === ESTADO_PEDIDO.Borrador || p.estado === ESTADO_PEDIDO.Enviado;
    }
    const u = this.auth.user();
    const createdBy = p.createdBy?.trim().toLowerCase();
    if (!createdBy || p.estado !== ESTADO_PEDIDO.Borrador) return false;
    return (
      createdBy === u?.nombreCompleto?.trim().toLowerCase() ||
      createdBy === u?.email?.trim().toLowerCase()
    );
  }

  confirmarEliminar(p: PedidoListDto): void {
    this.confirm.confirm({
      message: `¿Seguro que deseas eliminar el pedido ${p.numero}?`,
      header: 'Eliminar pedido',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Eliminar',
      rejectLabel: 'Cancelar',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => {
        this.pedidosSvc.delete(p.id).subscribe({
          next: () => {
            this.msg.add({ severity: 'success', summary: 'Eliminado', detail: `Pedido ${p.numero} eliminado.` });
            this.cargarPedidos();
          },
          error: (err) => {
            this.msg.add({
              severity: 'error',
              summary: 'Error',
              detail: err?.error?.message || 'No se pudo eliminar el pedido.',
            });
          },
        });
      },
    });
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

  private emptyForm() {
    const today = new Date().toISOString().slice(0, 10);
    return {
      obraId: null as string | null,
      proveedorId: null as string | null,
      fechaPedido: today,
      fechaEntregaPrevista: '',
      direccionEntrega: '',
      observaciones: '',
    };
  }
}
