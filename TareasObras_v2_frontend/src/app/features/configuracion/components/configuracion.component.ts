import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { InputNumberModule } from 'primeng/inputnumber';
import { InputTextModule } from 'primeng/inputtext';
import { TabsModule } from 'primeng/tabs';
import { TextareaModule } from 'primeng/textarea';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import {
  ConfiguracionEmpresaDto,
  ConfiguracionEmpresaService,
  UpdateConfiguracionEmpresaRequest,
} from '../../../core/services/configuracion-empresa.service';
import { NumeracionService } from '../../../core/services/numeracion.service';
import { ConfiguracionNumeracionDto } from '../../../core/models';

interface NumeracionRow extends ConfiguracionNumeracionDto {
  clave: 'obra' | 'presupuesto' | 'tarea' | 'pedido';
  titulo: string;
  descripcion: string;
  saving?: boolean;
}

@Component({
  selector: 'app-configuracion',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ButtonModule,
    CheckboxModule,
    InputNumberModule,
    InputTextModule,
    TabsModule,
    TextareaModule,
    ToastModule,
  ],
  providers: [MessageService],
  template: `
    <p-toast />

    <div class="space-y-5 max-w-5xl">
      <div>
        <h1 class="text-2xl font-bold text-surface-900 dark:text-surface-50">Configuración</h1>
        <p class="text-sm text-surface-500 mt-0.5">
          Datos corporativos, logotipo para hojas de pedido/documentos y reglas de numeración automática.
        </p>
      </div>

      <p-tabs value="empresa">
        <p-tablist>
          <p-tab value="empresa">Datos de Empresa</p-tab>
          <p-tab value="numeracion">Numeración Automática</p-tab>
        </p-tablist>

        <p-tabpanels>
          <!-- TAB EMPRESA -->
          <p-tabpanel value="empresa">
            <div class="space-y-5 pt-4">
              <!-- Logo corporativo -->
              <div class="bg-white dark:bg-surface-900 rounded-xl p-5 border border-surface-200 dark:border-surface-700">
                <h2 class="text-sm font-semibold uppercase tracking-wide text-surface-500 mb-3">
                  Logotipo de la Empresa
                </h2>
                <div class="flex flex-col sm:flex-row sm:items-center gap-5">
                  <div
                    class="w-48 h-24 rounded-xl border border-dashed border-surface-300 dark:border-surface-600 bg-surface-50 dark:bg-surface-800/50 flex items-center justify-center p-3 overflow-hidden shrink-0"
                  >
                    @if (empresa()?.logoDataUrl) {
                      <img
                        [src]="empresa()!.logoDataUrl"
                        alt="Logo de empresa"
                        class="max-w-full max-h-full object-contain"
                      />
                    } @else {
                      <div class="text-center text-xs text-surface-400">
                        <i class="pi pi-image text-xl block mb-1"></i>
                        Sin logotipo
                      </div>
                    }
                  </div>

                  <div class="space-y-2 flex-1">
                    <p class="text-xs text-surface-500">
                      Se mostrará en la cabecera de las hojas de pedido imprimibles / PDF. Formatos admitidos: PNG, JPG, WEBP o SVG (recomendado fondo transparente o blanco).
                    </p>
                    <div class="flex flex-wrap items-center gap-2">
                      <label
                        class="inline-flex items-center gap-2 px-3 py-1.5 rounded-lg text-sm font-medium bg-primary-600 text-white hover:bg-primary-700 cursor-pointer transition-colors"
                      >
                        <i class="pi pi-upload text-xs"></i>
                        <span>{{ uploadingLogo() ? 'Subiendo...' : 'Subir logotipo' }}</span>
                        <input
                          type="file"
                          accept=".png,.jpg,.jpeg,.webp,.svg"
                          (change)="onLogoSelected($event)"
                          [disabled]="uploadingLogo()"
                          class="hidden"
                        />
                      </label>

                      @if (empresa()?.tieneLogo) {
                        <p-button
                          label="Quitar logo"
                          icon="pi pi-trash"
                          severity="danger"
                          [outlined]="true"
                          size="small"
                          [loading]="uploadingLogo()"
                          (onClick)="eliminarLogo()"
                        />
                      }
                    </div>
                  </div>
                </div>
              </div>

              <!-- Datos Fiscales y Contacto -->
              <div class="bg-white dark:bg-surface-900 rounded-xl p-5 border border-surface-200 dark:border-surface-700 space-y-4">
                <div class="flex items-center justify-between">
                  <h2 class="text-sm font-semibold uppercase tracking-wide text-surface-500">
                    Datos Fiscales, Dirección y Taller
                  </h2>
                  <p-button
                    label="Guardar configuración"
                    icon="pi pi-save"
                    size="small"
                    [loading]="savingEmpresa()"
                    (onClick)="guardarEmpresa()"
                  />
                </div>

                <div class="grid grid-cols-1 md:grid-cols-3 gap-4">
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">Nombre comercial *</label>
                    <input
                      pInputText
                      type="text"
                      [(ngModel)]="form.nombreComercial"
                      placeholder="Ej. Carpintería Metálica López"
                      class="w-full"
                    />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">Razón social</label>
                    <input
                      pInputText
                      type="text"
                      [(ngModel)]="form.razonSocial"
                      placeholder="Ej. Carpintería Metálica López S.L."
                      class="w-full"
                    />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">CIF / NIF</label>
                    <input
                      pInputText
                      type="text"
                      [(ngModel)]="form.cifNif"
                      placeholder="Ej. B12345678"
                      class="w-full font-mono"
                    />
                  </div>
                </div>

                <div class="grid grid-cols-1 md:grid-cols-4 gap-4">
                  <div class="md:col-span-2">
                    <label class="block text-xs font-medium text-surface-500 mb-1">Dirección fiscal / principal</label>
                    <input
                      pInputText
                      type="text"
                      [(ngModel)]="form.direccion"
                      placeholder="Ej. Pol. Ind. Los Olivares, Calle C, Nave 12"
                      class="w-full"
                    />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">Código postal</label>
                    <input pInputText type="text" [(ngModel)]="form.codigoPostal" placeholder="28001" class="w-full" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">Población</label>
                    <input pInputText type="text" [(ngModel)]="form.poblacion" placeholder="Madrid" class="w-full" />
                  </div>
                </div>

                <div class="grid grid-cols-1 md:grid-cols-4 gap-4">
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">Provincia</label>
                    <input pInputText type="text" [(ngModel)]="form.provincia" placeholder="Madrid" class="w-full" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">Teléfono</label>
                    <input pInputText type="text" [(ngModel)]="form.telefono" placeholder="600 000 000" class="w-full" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">Email</label>
                    <input pInputText type="email" [(ngModel)]="form.email" placeholder="pedidos@tuempresa.com" class="w-full" />
                  </div>
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">Web</label>
                    <input pInputText type="text" [(ngModel)]="form.web" placeholder="www.tuempresa.com" class="w-full" />
                  </div>
                </div>

                <div class="border-t border-surface-200 dark:border-surface-700 pt-4 space-y-3">
                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">
                      Dirección de entrega en Taller / Almacén (por defecto para pedidos sin obra)
                    </label>
                    <input
                      pInputText
                      type="text"
                      [(ngModel)]="form.direccionTallerEntrega"
                      placeholder="Si se deja vacía, se usará la dirección fiscal principal"
                      class="w-full"
                    />
                  </div>

                  <div>
                    <label class="block text-xs font-medium text-surface-500 mb-1">
                      Notas fijas al pie de hojas de pedido (horario de descarga, condiciones...)
                    </label>
                    <textarea
                      pTextarea
                      rows="2"
                      [(ngModel)]="form.notasPiePedido"
                      placeholder="Ej. Horario de descarga en taller: L-V de 08:00 a 14:00 y 15:30 a 18:00. Avisar antes de descargar."
                      class="w-full"
                    ></textarea>
                  </div>
                </div>
              </div>
            </div>
          </p-tabpanel>

          <!-- TAB NUMERACIÓN -->
          <p-tabpanel value="numeracion">
            <div class="space-y-4 pt-4">
              <p class="text-xs text-surface-500">
                Tokens disponibles: <code class="font-mono">{{ '{yyyy}' }}</code> (año 4 cifras),
                <code class="font-mono">{{ '{yy}' }}</code> (año 2 cifras),
                <code class="font-mono">{{ '{n}' }}</code> (contador obligatorio) y
                <code class="font-mono">{{ '{obra}' }}</code> (solo tareas).
              </p>

              <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
                @for (row of numeraciones(); track row.tipo) {
                  <div class="bg-white dark:bg-surface-900 rounded-xl p-4 border border-surface-200 dark:border-surface-700 space-y-3">
                    <div class="flex items-center justify-between">
                      <div>
                        <h3 class="font-semibold text-sm text-surface-900 dark:text-surface-50">{{ row.titulo }}</h3>
                        <p class="text-xs text-surface-500">{{ row.descripcion }}</p>
                      </div>
                      <span class="font-mono text-xs px-2 py-1 rounded bg-surface-100 dark:bg-surface-800 text-primary-600 font-semibold">
                        {{ row.ejemplo }}
                      </span>
                    </div>

                    <div class="grid grid-cols-3 gap-3">
                      <div class="col-span-2">
                        <label class="block text-xs text-surface-500 mb-1">Formato</label>
                        <input pInputText type="text" [(ngModel)]="row.formato" class="w-full font-mono text-sm" />
                      </div>
                      <div>
                        <label class="block text-xs text-surface-500 mb-1">Cifras</label>
                        <p-inputNumber [(ngModel)]="row.relleno" [min]="1" [max]="8" class="w-full" inputStyleClass="w-full" />
                      </div>
                    </div>

                    <div class="flex items-center justify-between pt-1">
                      <div class="flex items-center gap-2">
                        <p-checkbox [(ngModel)]="row.reinicioAnual" [binary]="true" [inputId]="'reinicio-' + row.tipo" />
                        <label [for]="'reinicio-' + row.tipo" class="text-xs cursor-pointer">Reiniciar cada año</label>
                      </div>
                      <p-button
                        label="Guardar"
                        icon="pi pi-check"
                        size="small"
                        [outlined]="true"
                        [loading]="!!row.saving"
                        (onClick)="guardarNumeracion(row)"
                      />
                    </div>
                  </div>
                }
              </div>
            </div>
          </p-tabpanel>
        </p-tabpanels>
      </p-tabs>
    </div>
  `,
})
export class ConfiguracionComponent implements OnInit {
  private empresaSvc = inject(ConfiguracionEmpresaService);
  private numeracionSvc = inject(NumeracionService);
  private msg = inject(MessageService);

  empresa = signal<ConfiguracionEmpresaDto | null>(null);
  numeraciones = signal<NumeracionRow[]>([]);
  savingEmpresa = signal(false);
  uploadingLogo = signal(false);

  form: UpdateConfiguracionEmpresaRequest = {
    nombreComercial: '',
    razonSocial: '',
    cifNif: '',
    direccion: '',
    codigoPostal: '',
    poblacion: '',
    provincia: '',
    telefono: '',
    email: '',
    web: '',
    direccionTallerEntrega: '',
    notasPiePedido: '',
  };

  ngOnInit(): void {
    this.cargarEmpresa();
    this.cargarNumeraciones();
  }

  cargarEmpresa(): void {
    this.empresaSvc.get().subscribe({
      next: (data) => {
        this.empresa.set(data);
        this.form = {
          nombreComercial: data.nombreComercial ?? '',
          razonSocial: data.razonSocial ?? '',
          cifNif: data.cifNif ?? '',
          direccion: data.direccion ?? '',
          codigoPostal: data.codigoPostal ?? '',
          poblacion: data.poblacion ?? '',
          provincia: data.provincia ?? '',
          telefono: data.telefono ?? '',
          email: data.email ?? '',
          web: data.web ?? '',
          direccionTallerEntrega: data.direccionTallerEntrega ?? '',
          notasPiePedido: data.notasPiePedido ?? '',
        };
      },
      error: () => {
        this.msg.add({ severity: 'error', summary: 'Error', detail: 'No se pudo cargar la configuración de empresa.' });
      },
    });
  }

  guardarEmpresa(): void {
    if (!this.form.nombreComercial?.trim()) {
      this.msg.add({ severity: 'warn', summary: 'Falta nombre', detail: 'Indica al menos el nombre comercial de la empresa.' });
      return;
    }

    this.savingEmpresa.set(true);
    this.empresaSvc.update(this.form).subscribe({
      next: (saved) => {
        this.empresa.set(saved);
        this.savingEmpresa.set(false);
        this.msg.add({ severity: 'success', summary: 'Guardado', detail: 'Datos de empresa actualizados.' });
      },
      error: (err) => {
        this.savingEmpresa.set(false);
        this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo guardar.' });
      },
    });
  }

  onLogoSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = '';
    if (!file) return;

    this.uploadingLogo.set(true);
    this.empresaSvc.uploadLogo(file).subscribe({
      next: (updated) => {
        this.empresa.set(updated);
        this.uploadingLogo.set(false);
        this.msg.add({ severity: 'success', summary: 'Logo actualizado', detail: 'El logotipo se ha guardado correctamente.' });
      },
      error: (err) => {
        this.uploadingLogo.set(false);
        this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo subir el logo.' });
      },
    });
  }

  eliminarLogo(): void {
    this.uploadingLogo.set(true);
    this.empresaSvc.deleteLogo().subscribe({
      next: (updated) => {
        this.empresa.set(updated);
        this.uploadingLogo.set(false);
        this.msg.add({ severity: 'info', summary: 'Logo eliminado', detail: 'Se ha eliminado el logotipo.' });
      },
      error: (err) => {
        this.uploadingLogo.set(false);
        this.msg.add({ severity: 'error', summary: 'Error', detail: err?.error?.message || 'No se pudo eliminar el logo.' });
      },
    });
  }

  cargarNumeraciones(): void {
    const meta: Record<number, { clave: NumeracionRow['clave']; titulo: string; descripcion: string }> = {
      1: { clave: 'obra', titulo: 'Obras', descripcion: 'Código de cada obra' },
      2: { clave: 'presupuesto', titulo: 'Presupuestos', descripcion: 'Número de presupuesto' },
      3: { clave: 'tarea', titulo: 'Tareas', descripcion: 'Código de tarea dentro de obra' },
      4: { clave: 'pedido', titulo: 'Pedidos a Proveedor', descripcion: 'Número de pedido de material' },
    };

    this.numeracionSvc.getConfiguraciones().subscribe({
      next: (list) => {
        const rows: NumeracionRow[] = list
          .filter((c) => meta[c.tipo])
          .map((c) => ({ ...c, ...meta[c.tipo] }));
        this.numeraciones.set(rows);
      },
    });
  }

  guardarNumeracion(row: NumeracionRow): void {
    row.saving = true;
    this.numeracionSvc
      .actualizarConfiguracion(row.clave, {
        formato: row.formato,
        relleno: row.relleno,
        reinicioAnual: row.reinicioAnual,
      })
      .subscribe({
        next: () => {
          row.saving = false;
          this.msg.add({ severity: 'success', summary: 'Guardado', detail: `Numeración de ${row.titulo} actualizada.` });
          this.cargarNumeraciones();
        },
        error: (err) => {
          row.saving = false;
          const detail = err?.error?.errors?.[0]?.message || err?.error?.message || 'No se pudo guardar la numeración.';
          this.msg.add({ severity: 'error', summary: 'Validación', detail });
        },
      });
  }
}
