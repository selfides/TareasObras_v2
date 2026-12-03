import { Routes } from '@angular/router';
import { authGuard, adminGuard, supervisorGuard } from './core/guards/guards';

export const routes: Routes = [
  {
    path: 'portal-operario',
    loadComponent: () => import('./features/portal-operario/portal-operario.component').then(m => m.PortalOperarioComponent),
    canActivate: [authGuard]
  },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  {
    path: 'auth',
    loadChildren: () => import('./features/auth/auth.routes').then(m => m.AUTH_ROUTES)
  },
  {
    path: '',
    loadComponent: () => import('./shared/components/layout/shell.component').then(m => m.ShellComponent),
    canActivate: [authGuard],
    children: [
      {
        path: 'dashboard',
        loadComponent: () => import('./features/dashboard/components/dashboard.component').then(m => m.DashboardComponent)
      },
      {
        path: 'obras',
        loadComponent: () => import('./features/obras/components/obras-list.component').then(m => m.ObrasListComponent)
      },
      {
        path: 'obras/nueva',
        redirectTo: () => '/obras?nueva=true'
      },
      {
        path: 'obras/:id',
        loadComponent: () => import('./features/obras/components/obra-detail.component').then(m => m.ObraDetailComponent)
      },
      {
        path: 'obras/:id/editar',
        redirectTo: (route) => `/obras/${route.params['id']}?editar=true`
      },
      {
        path: 'obras/:id/tareas',
        loadComponent: () => import('./features/tareas/components/tareas-kanban.component').then(m => m.TareasKanbanComponent)
      },
      {
        path: 'tareas',
        loadComponent: () => import('./features/tareas/components/tareas-global.component').then(m => m.TareasGlobalComponent)
      },
      {
        path: 'materiales',
        loadComponent: () => import('./features/materiales/components/materiales-global.component').then(m => m.MaterialesGlobalComponent)
      },
      {
        path: 'pedidos',
        loadComponent: () => import('./features/pedidos/components/pedidos-list.component').then(m => m.PedidosListComponent)
      },
      {
        path: 'pedidos/:id',
        loadComponent: () => import('./features/pedidos/components/pedido-detail.component').then(m => m.PedidoDetailComponent)
      },
      {
        path: 'catalogo',
        loadComponent: () => import('./features/catalogo/components/catalogo-maestro.component').then(m => m.CatalogoMaestroComponent),
        canActivate: [supervisorGuard]
      },
      {
        path: 'partes-trabajo',
        loadComponent: () => import('./features/diario/components/partes-trabajo.component').then(m => m.PartesTrabajoComponent)
      },
      {
        path: 'diario',
        redirectTo: 'partes-trabajo'
      },
      {
        path: 'usuarios',
        loadComponent: () => import('./features/usuarios/components/usuarios.component').then(m => m.UsuariosComponent),
        canActivate: [adminGuard]
      },
      {
        path: 'configuracion',
        loadComponent: () => import('./features/configuracion/components/configuracion.component').then(m => m.ConfiguracionComponent),
        canActivate: [adminGuard]
      },
      {
        path: 'operarios',
        loadComponent: () => import('./features/operarios/components/operarios.component').then(m => m.OperariosComponent)
      },
      {
        path: 'proveedores',
        loadComponent: () => import('./features/proveedores/components/proveedores.component').then(m => m.ProveedoresComponent)
      },
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];
