import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TabsModule } from 'primeng/tabs';
import { TagModule } from 'primeng/tag';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { ConfirmationService, MessageService } from 'primeng/api';
import { AuthService } from '../../../core/auth/auth.service';
import { FamiliasMaterialService } from '../../../core/services/familias-material.service';
import { AcabadosService } from '../../../core/services/acabados.service';
import {
  AcabadoDto,
  FamiliaMaterialDto,
  TIPO_LINEA_PEDIDO,
  TipoLineaPedido,
  UNIDAD_PRECIO_PEDIDO,
  UnidadPrecioPedido,
} from '../../../core/models/pedidos.models';

@Component({
  selector: 'app-catalogo-maestro',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    ConfirmDialogModule,
    DialogModule,
    InputNumberModule,
    InputTextModule,
    SelectModule,
    TableModule,
    TabsModule,
    TagModule,
    TextareaModule,
    ToastModule,
  ],
  providers: [MessageService, ConfirmationService],
  template: `
    <p-toast />
    <p-confirmDialog />

    <div class="space-y-5">
      <div>
        <h1 class="text-2xl font-bold text-surface-900 dark:text-surface-50">Catálogo Taller</h1>
        <p class="text-sm text-surface-500 mt-0.5">
          Maestros estilo PrefGest: familias de material (comportamiento en pedidos y corte) y acabados reutilizables.
        </p>
      </div>

      <p-tabs value="familias">
        <p-tablist>
          <p-tab value="familias">Familias de Material ({{ familias().length }})</p-tab>
          <p-tab value="acabados">Acabados y Colores ({{ acabados().length }})</p-tab>
        </p-tablist>

        <p-tabpanels>
          <!-- TAB FAMILIAS -->
          <p-tabpanel value="familias">
            <div class="space-y-4 pt-3">
              <div class="flex justify-end">
                <p-button label="Nueva familia" icon="pi pi-plus" size="small" (onClick)="abrirNuevaFamilia()" />
              </div>

              <div class="bg-white dark:bg-surface-900 rounded-xl border border-surface-200 dark:border-surface-700 overflow-hidden">
                <p-table [value]="familias()" [loading]="loadingFamilias()" styleClass="p-datatable-sm" responsiveLayout="scroll">
                  <ng-template #header>
                    <tr>
                      <th>Código</th>
                      <th>Nombre</th>
                      <th>Comportamiento</th>
                      <th>Material / Ud.</th>
                      <th class="text-center">Acabado / Bicolor / Corte</th>
                      <th>Estado</th>
                      <th class="text-right">Acciones</th>
                    </tr>
                  </ng-template>
                  <ng-template #body let-f>
                    <tr>
                      <td class="font-mono text-xs font-semibold">{{ f.codigo }}</td>
                      <td>
                        <div class="font-medium text-sm">{{ f.nombre }}</div>
                        @if (f.familiaPadreNombre) {
                          <div class="text-xs text-surface-400">Padre: {{ f.familiaPadreNombre }}</div>
                        }
                      </td>
                      <td>
                        <p-tag [value]="f.tipoComportamientoNombre" severity="info" />
                      </td>
                      <td class="text-xs text-surface-600 dark:text-surface-300">
                        {{ f.materialDefecto || '—' }} · {{ f.unidadDefecto }}
                      </td>
                      <td class="text-center text-xs space-x-1">
                        @if (f.permiteAcabado) {
                          <span class="px-1.5 py-0.5 rounded bg-surface-100 dark:bg-surface-800">Acabado</span>
                        }
                        @if (f.permiteBicolor) {
                          <span class="px-1.5 py-0.5 rounded bg-purple-100 text-purple-700">Bicolor</span>
                        }
                        @if (f.esOptimizableCorte) {
                          <span class="px-1.5 py-0.5 rounded bg-blue-100 text-blue-700">Corte</span>
                        }
                      </td>
                      <td>
                        <p-tag [value]="f.activa ? 'Activa' : 'Inactiva'" [severity]="f.activa ? 'success' : 'secondary'" />
                      </td>
                      <td class="text-right whitespace-nowrap">
                        <p-button icon="pi pi-pencil" [text]="true" size="small" (onClick)="abrirEditarFamilia(f)" />
                        @if (auth.isAdmin()) {
                          <p-button icon="pi pi-trash" [text]="true" severity="danger" size="small" (onClick)="eliminarFamilia(f)" />
                        }
                      </td>
                    </tr>
                  </ng-template>
                </p-table>
              </div>
            </div>
          </p-tabpanel>

          <!-- TAB ACABADOS -->
          <p-tabpanel value="acabados">
            <div class="space-y-4 pt-3">
              <div class="flex justify-end">
                <p-button label="Nuevo acabado" icon="pi pi-plus" size="small" (onClick)="abrirNuevoAcabado()" />
              </div>

              <div class="bg-white dark:bg-surface-900 rounded-xl border border-surface-200 dark:border-surface-700 overflow-hidden">
                <p-table [value]="acabados()" [loading]="loadingAcabados()" styleClass="p-datatable-sm" responsiveLayout="scroll">
                  <ng-template #header>
                    <tr>
                      <th>Muestra</th>
                      <th>Código</th>
                      <th>Nombre</th>
                      <th>Grupo</th>
                      <th class="text-right">Incremento %</th>
                      <th>Estado</th>
                      <th class="text-right">Acciones</th>
                    </tr>
                  </ng-template>
                  <ng-template #body let-a>
                    <tr>
                      <td>
                        <span
                          class="inline-block w-6 h-6 rounded-md border border-surface-300 shadow-xs align-middle"
                          [style.background]="a.colorHex || '#e2e8f0'"
                          [title]="a.colorHex || 'Sin color'"
                        ></span>
                      </td>
                      <td class="font-mono text-xs font-semibold">{{ a.codigo }}</td>
                      <td class="font-medium text-sm">{{ a.nombre }}</td>
                      <td class="text-xs text-surface-600 dark:text-surface-300">{{ a.grupoNombre }}</td>
                      <td class="text-right font-mono text-xs">
                        {{ a.incrementoPorcentaje !== null && a.incrementoPorcentaje !== undefined ? (a.incrementoPorcentaje + ' %') : '—' }}
                      </td>
                      <td>
                        <p-tag [value]="a.activo ? 'Activo' : 'Inactivo'" [severity]="a.activo ? 'success' : 'secondary'" />
                      </td>
                      <td class="text-right whitespace-nowrap">
                        <p-button icon="pi pi-pencil" [text]="true" size="small" (onClick)="abrirEditarAcabado(a)" />
                        @if (auth.isAdmin()) {
                          <p-button icon="pi pi-trash" [text]="true" severity="danger" size="small" (onClick)="eliminarAcabado(a)" />
                        }
                      </td>
                    </tr>
                  </ng-template>
                </p-table>
              </div>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>
    </div>

    <!-- Modal Familia -->
    <p-dialog
      [header]="editingFamiliaId ? 'Editar Familia de Material' : 'Nueva Familia de Material'"
      [(visible)]="dlgFamilia"
      [modal]="true"
      [style]="{ width: '38rem', maxWidth: '96vw' }"
    >
      <div class="space-y-3 pt-2">
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Código *</label>
            <input pInputText type="text" [(ngModel)]="familiaForm.codigo" placeholder="Ej. PERF-COR70" class="w-full" />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Nombre *</label>
            <input pInputText type="text" [(ngModel)]="familiaForm.nombre" placeholder="Ej. Cortizo COR-70" class="w-full" />
          </div>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Tipo de comportamiento *</label>
            <p-select
              [options]="tipoOptions"
              [(ngModel)]="familiaForm.tipoComportamiento"
              optionLabel="label"
              optionValue="value"
              class="w-full"
            />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Familia padre (opcional, para series)</label>
            <p-select
              [options]="familiasPadreDisponibles()"
              [(ngModel)]="familiaForm.familiaPadreId"
              optionLabel="nombre"
              optionValue="id"
              placeholder="Ninguna (familia principal)"
              [showClear]="true"
              class="w-full"
            />
          </div>
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Material defecto</label>
            <input pInputText type="text" [(ngModel)]="familiaForm.materialDefecto" placeholder="Aluminio, PVC..." class="w-full" />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Unidad defecto</label>
            <input pInputText type="text" [(ngModel)]="familiaForm.unidadDefecto" placeholder="ud, barra, chapa" class="w-full" />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Facturación defecto</label>
            <p-select
              [options]="unidadPrecioOptions"
              [(ngModel)]="familiaForm.unidadPrecioDefecto"
              optionLabel="label"
              optionValue="value"
              class="w-full"
            />
          </div>
        </div>

        <div class="flex flex-wrap gap-4 pt-1">
          <div class="flex items-center gap-2">
            <p-checkbox [(ngModel)]="familiaForm.permiteAcabado" [binary]="true" inputId="fAcab" />
            <label for="fAcab" class="text-sm cursor-pointer">Permite acabado</label>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox [(ngModel)]="familiaForm.permiteBicolor" [binary]="true" inputId="fBicolor" />
            <label for="fBicolor" class="text-sm cursor-pointer">Permite bicolor (ext/int)</label>
          </div>
          <div class="flex items-center gap-2">
            <p-checkbox [(ngModel)]="familiaForm.esOptimizableCorte" [binary]="true" inputId="fCorte" />
            <label for="fCorte" class="text-sm cursor-pointer">Optimizable en corte 1D/2D</label>
          </div>
          @if (editingFamiliaId) {
            <div class="flex items-center gap-2">
              <p-checkbox [(ngModel)]="familiaForm.activa" [binary]="true" inputId="fActiva" />
              <label for="fActiva" class="text-sm cursor-pointer">Activa</label>
            </div>
          }
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Orden</label>
            <p-inputNumber [(ngModel)]="familiaForm.orden" [min]="0" class="w-full" inputStyleClass="w-full" />
          </div>
          <div class="sm:col-span-2">
            <label class="block text-xs font-medium text-surface-500 mb-1">Descripción</label>
            <input pInputText type="text" [(ngModel)]="familiaForm.descripcion" class="w-full" />
          </div>
        </div>
      </div>

      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="dlgFamilia = false" />
        <p-button label="Guardar" icon="pi pi-check" [loading]="saving()" (onClick)="guardarFamilia()" />
      </ng-template>
    </p-dialog>

    <!-- Modal Acabado -->
    <p-dialog
      [header]="editingAcabadoId ? 'Editar Acabado' : 'Nuevo Acabado'"
      [(visible)]="dlgAcabado"
      [modal]="true"
      [style]="{ width: '32rem', maxWidth: '96vw' }"
    >
      <div class="space-y-3 pt-2">
        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Código *</label>
            <input pInputText type="text" [(ngModel)]="acabadoForm.codigo" placeholder="Ej. RAL7016T" class="w-full" />
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Grupo</label>
            <p-select
              [options]="grupoAcabadoOptions"
              [(ngModel)]="acabadoForm.grupo"
              optionLabel="label"
              optionValue="value"
              class="w-full"
            />
          </div>
        </div>

        <div>
          <label class="block text-xs font-medium text-surface-500 mb-1">Nombre *</label>
          <input pInputText type="text" [(ngModel)]="acabadoForm.nombre" placeholder="Ej. Lacado RAL 7016 Texturado" class="w-full" />
        </div>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Color visual (Hex)</label>
            <div class="flex items-center gap-2">
              <input
                type="color"
                [(ngModel)]="acabadoForm.colorHex"
                class="w-10 h-9 rounded border border-surface-300 cursor-pointer bg-transparent"
              />
              <input pInputText type="text" [(ngModel)]="acabadoForm.colorHex" placeholder="#383E42" class="flex-1 font-mono" />
            </div>
          </div>
          <div>
            <label class="block text-xs font-medium text-surface-500 mb-1">Incremento orientativo (%)</label>
            <p-inputNumber
              [(ngModel)]="acabadoForm.incrementoPorcentaje"
              [min]="0"
              [max]="200"
              [maxFractionDigits]="2"
              suffix=" %"
              class="w-full"
              inputStyleClass="w-full"
            />
          </div>
        </div>

        @if (editingAcabadoId) {
          <div class="flex items-center gap-2 pt-1">
            <p-checkbox [(ngModel)]="acabadoForm.activo" [binary]="true" inputId="aActivo" />
            <label for="aActivo" class="text-sm cursor-pointer">Activo</label>
          </div>
        }
      </div>

      <ng-template #footer>
        <p-button label="Cancelar" severity="secondary" [text]="true" (onClick)="dlgAcabado = false" />
        <p-button label="Guardar" icon="pi pi-check" [loading]="saving()" (onClick)="guardarAcabado()" />
      </ng-template>
    </p-dialog>
  `,
})
export class CatalogoMaestroComponent implements OnInit {
  auth = inject(AuthService);
  private familiasSvc = inject(FamiliasMaterialService);
  private acabadosSvc = inject(AcabadosService);
  private msg = inject(MessageService);
  private confirm = inject(ConfirmationService);

  familias = signal<FamiliaMaterialDto[]>([]);
  acabados = signal<AcabadoDto[]>([]);
  loadingFamilias = signal(false);
  loadingAcabados = signal(false);
  saving = signal(false);

  dlgFamilia = false;
  editingFamiliaId: string | null = null;
  familiaForm = this.emptyFamiliaForm();

  dlgAcabado = false;
  editingAcabadoId: string | null = null;
  acabadoForm = this.emptyAcabadoForm();

  tipoOptions = [
    { label: 'Accesorio', value: TIPO_LINEA_PEDIDO.Accesorio },
    { label: 'Barra / Perfil', value: TIPO_LINEA_PEDIDO.Barra },
    { label: 'Vidrio', value: TIPO_LINEA_PEDIDO.Vidrio },
    { label: 'Chapa / Panel', value: TIPO_LINEA_PEDIDO.Chapa },
    { label: 'Otro / Consumible', value: TIPO_LINEA_PEDIDO.Otro },
  ];

  unidadPrecioOptions = [
    { label: '€/ud', value: UNIDAD_PRECIO_PEDIDO.PorUnidad },
    { label: '€/ml', value: UNIDAD_PRECIO_PEDIDO.PorMetroLineal },
    { label: '€/m²', value: UNIDAD_PRECIO_PEDIDO.PorMetroCuadrado },
    { label: '€/kg', value: UNIDAD_PRECIO_PEDIDO.PorKg },
  ];

  grupoAcabadoOptions = [
    { label: 'Lacado', value: 1 },
    { label: 'Anodizado', value: 2 },
    { label: 'Foliado PVC', value: 3 },
    { label: 'Bruto', value: 4 },
    { label: 'Galvanizado', value: 5 },
    { label: 'Inox', value: 6 },
    { label: 'Otro', value: 99 },
  ];

  ngOnInit(): void {
    this.cargarFamilias();
    this.cargarAcabados();
  }

  cargarFamilias(): void {
    this.loadingFamilias.set(true);
    this.familiasSvc.getAll(false).subscribe({
      next: (data) => {
        this.familias.set(data);
        this.loadingFamilias.set(false);
      },
      error: () => this.loadingFamilias.set(false),
    });
  }

  cargarAcabados(): void {
    this.loadingAcabados.set(true);
    this.acabadosSvc.getAll(false).subscribe({
      next: (data) => {
        this.acabados.set(data);
        this.loadingAcabados.set(false);
      },
      error: () => this.loadingAcabados.set(false),
    });
  }

  // ─── Familias ───────────────────────────────────────────────────────────

  familiasPadreDisponibles(): FamiliaMaterialDto[] {
    return this.familias().filter((f) => f.id !== this.editingFamiliaId);
  }

  abrirNuevaFamilia(): void {
    this.editingFamiliaId = null;
    this.familiaForm = this.emptyFamiliaForm();
    this.dlgFamilia = true;
  }

  abrirEditarFamilia(f: FamiliaMaterialDto): void {
    this.editingFamiliaId = f.id;
    this.familiaForm = {
      codigo: f.codigo,
      nombre: f.nombre,
      descripcion: f.descripcion ?? '',
      familiaPadreId: f.familiaPadreId ?? null,
      tipoComportamiento: f.tipoComportamiento,
      materialDefecto: f.materialDefecto ?? '',
      unidadDefecto: f.unidadDefecto,
      unidadPrecioDefecto: f.unidadPrecioDefecto,
      permiteAcabado: f.permiteAcabado,
      permiteBicolor: f.permiteBicolor,
      esOptimizableCorte: f.esOptimizableCorte,
      activa: f.activa,
      orden: f.orden,
    };
    this.dlgFamilia = true;
  }

  guardarFamilia(): void {
    if (!this.familiaForm.codigo.trim() || !this.familiaForm.nombre.trim()) {
      this.msg.add({ severity: 'warn', summary: 'Faltan datos', detail: 'Código y nombre son obligatorios.' });
      return;
    }

    this.saving.set(true);
    const payload: any = {
      ...this.familiaForm,
      descripcion: this.familiaForm.descripcion || null,
      materialDefecto: this.familiaForm.materialDefecto || null,
    };

    const req$ = this.editingFamiliaId
      ? this.familiasSvc.update(this.editingFamiliaId, payload)
      : this.familiasSvc.create(payload);

    req$.subscribe({
      next: () => {
        this.saving.set(false);
        this.dlgFamilia = false;
        this.msg.add({ severity: 'success', summary: 'Guardado', detail: 'Familia guardada correctamente.' });
        this.cargarFamilias();
      },
      error: (err) => {
        this.saving.set(false);
        this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo guardar.' });
      },
    });
  }

  eliminarFamilia(f: FamiliaMaterialDto): void {
    this.confirm.confirm({
      message: `¿Eliminar la familia "${f.nombre}"?`,
      header: 'Eliminar familia',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Eliminar',
      rejectLabel: 'Cancelar',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => {
        this.familiasSvc.delete(f.id).subscribe({
          next: () => {
            this.msg.add({ severity: 'success', summary: 'Eliminada', detail: 'Familia eliminada.' });
            this.cargarFamilias();
          },
          error: (err) => {
            this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo eliminar.' });
          },
        });
      },
    });
  }

  // ─── Acabados ───────────────────────────────────────────────────────────

  abrirNuevoAcabado(): void {
    this.editingAcabadoId = null;
    this.acabadoForm = this.emptyAcabadoForm();
    this.dlgAcabado = true;
  }

  abrirEditarAcabado(a: AcabadoDto): void {
    this.editingAcabadoId = a.id;
    this.acabadoForm = {
      codigo: a.codigo,
      nombre: a.nombre,
      grupo: a.grupo,
      colorHex: a.colorHex || '#383E42',
      incrementoPorcentaje: a.incrementoPorcentaje ?? null,
      activo: a.activo,
    };
    this.dlgAcabado = true;
  }

  guardarAcabado(): void {
    if (!this.acabadoForm.codigo.trim() || !this.acabadoForm.nombre.trim()) {
      this.msg.add({ severity: 'warn', summary: 'Faltan datos', detail: 'Código y nombre son obligatorios.' });
      return;
    }

    this.saving.set(true);
    const payload: any = {
      ...this.acabadoForm,
      colorHex: this.acabadoForm.colorHex || null,
    };

    const req$ = this.editingAcabadoId
      ? this.acabadosSvc.update(this.editingAcabadoId, payload)
      : this.acabadosSvc.create(payload);

    req$.subscribe({
      next: () => {
        this.saving.set(false);
        this.dlgAcabado = false;
        this.msg.add({ severity: 'success', summary: 'Guardado', detail: 'Acabado guardado correctamente.' });
        this.cargarAcabados();
      },
      error: (err) => {
        this.saving.set(false);
        this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo guardar.' });
      },
    });
  }

  eliminarAcabado(a: AcabadoDto): void {
    this.confirm.confirm({
      message: `¿Eliminar el acabado "${a.nombre}"?`,
      header: 'Eliminar acabado',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Eliminar',
      rejectLabel: 'Cancelar',
      acceptButtonStyleClass: 'p-button-danger',
      accept: () => {
        this.acabadosSvc.delete(a.id).subscribe({
          next: () => {
            this.msg.add({ severity: 'success', summary: 'Eliminado', detail: 'Acabado eliminado.' });
            this.cargarAcabados();
          },
          error: (err) => {
            this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo eliminar.' });
          },
        });
      },
    });
  }

  private emptyFamiliaForm() {
    return {
      codigo: '',
      nombre: '',
      descripcion: '',
      familiaPadreId: null as string | null,
      tipoComportamiento: TIPO_LINEA_PEDIDO.Barra as TipoLineaPedido,
      materialDefecto: '',
      unidadDefecto: 'ud',
      unidadPrecioDefecto: UNIDAD_PRECIO_PEDIDO.PorUnidad as UnidadPrecioPedido,
      permiteAcabado: true,
      permiteBicolor: false,
      esOptimizableCorte: false,
      activa: true,
      orden: 100,
    };
  }

  private emptyAcabadoForm() {
    return {
      codigo: '',
      nombre: '',
      grupo: 1,
      colorHex: '#383E42',
      incrementoPorcentaje: null as number | null,
      activo: true,
    };
  }
}
