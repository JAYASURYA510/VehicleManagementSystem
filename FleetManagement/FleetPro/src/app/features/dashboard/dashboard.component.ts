import {ChangeDetectorRef, Component, ElementRef, OnDestroy, OnInit, ViewChild, computed, inject, signal
} from '@angular/core';
import { CommonModule, CurrencyPipe, DecimalPipe } from '@angular/common';
import {AbstractControl, FormBuilder, FormsModule, ReactiveFormsModule, ValidationErrors} from '@angular/forms';
import { MatTableDataSource, MatTableModule } from '@angular/material/table';
import { MatSort, MatSortModule } from '@angular/material/sort';
import { MatPaginator, MatPaginatorModule } from '@angular/material/paginator';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormField, MatOption, MatSelect } from '@angular/material/select';
import { NgxSelectModule } from 'ngx-select-ex';
import { ToastrService } from 'ngx-toastr';
import { Subject, takeUntil } from 'rxjs';
import { Chart, registerables } from 'chart.js';

import { CommanService } from '../../core/services/comman.service';
import { DateTimePickerService } from '../../core/services/datetime-picker.service';
import { DateTimePickerComponent } from '../../shared/datetime-picker/datetime-picker';
import { DashboardSummary, UserRole, VehicleSummary } from '../../core/models';

Chart.register(...registerables);

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    CurrencyPipe,
    DecimalPipe,
    FormsModule,
    ReactiveFormsModule,
    MatTableModule,
    MatSortModule,
    MatPaginatorModule,
    MatButtonModule,
    MatIconModule,
    MatFormField,
    MatOption,
    MatSelect,
    NgxSelectModule,
    DateTimePickerComponent
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.css'
})
export class DashboardComponent implements OnInit, OnDestroy {
  private readonly api = inject(CommanService);
  private readonly fb = inject(FormBuilder);
  private readonly alert = inject(ToastrService);
  private readonly dateTimePickerService = inject(DateTimePickerService);
  private readonly cdr = inject(ChangeDetectorRef);

  protected readonly unsubscribe$ = new Subject<void>();

  private localStorageData = JSON.parse(
    localStorage.getItem('fleetpro_user') || '{}'
  );
  private tenantId =
    localStorage.getItem('fleetPro_TenantId') || this.localStorageData?.tenantId || '';
  private role = this.localStorageData?.role;
  private userId = this.localStorageData?.userId;

  @ViewChild('trendChart') trendChartRef?: ElementRef<HTMLCanvasElement>;
  @ViewChild('profitChart') profitChartRef?: ElementRef<HTMLCanvasElement>;

  sort!: MatSort;
  paginator!: MatPaginator;

  @ViewChild(MatSort)
  set matSort(sort: MatSort | undefined) {
    if (sort) {
      this.sort = sort;
      this.dataSource.sort = sort;
    }
  }

  @ViewChild(MatPaginator)
  set matPaginator(paginator: MatPaginator | undefined) {
    if (paginator) {
      this.paginator = paginator;
      this.dataSource.paginator = paginator;
    }
  }

  summary = signal<DashboardSummary | null>(null);
  vehicleList: any[] = [];
  loading = signal(true);

  readonly hasTrendData = computed(
    () => (this.summary()?.financialTrend?.length ?? 0) > 0
  );
  readonly hasProfitData = computed(() =>
    (this.summary()?.profitDistribution ?? []).some(p => p.value !== 0)
  );

  dataSource = new MatTableDataSource<VehicleSummary>([]);

  displayedColumns: string[] = [
    'serialNo',
    'registrationNumber',
    'driverName',
    'tripCount',
    'totalDiesel',
    'totalToll',
    'totalWorkshop',
    'totalSpend',
    'totalReturns',
    'netProfit',
    'averageMileage'
  ];

  pageSize = 10;

  filterForm = this.fb.group(
    {
      vehicleId: this.fb.control<string | null>(null),
      fromDate: [new Date()],
      toDate: [new Date()]
    },
    { validators: dateRangeValidator }
  );

  private trendChart?: Chart;
  private profitChart?: Chart;

  get selectedFromDate(): Date | null {
    const val: any = this.filterForm.get('fromDate')?.value;
    if (!val) return null;
    return val instanceof Date ? val : new Date(val);
  }

  get totalPages(): number {
    if (!this.paginator || !this.paginator.pageSize) {
      return 0;
    }
    return Math.ceil(this.paginator.length / this.paginator.pageSize);
  }

  get totalRecords(): number {
    return this.dataSource.data.length;
  }

  get startRecord(): number {
    if (!this.paginator || this.totalRecords === 0) {
      return 0;
    }
    return this.paginator.pageIndex * this.paginator.pageSize + 1;
  }

  get endRecord(): number {
    if (!this.paginator || this.totalRecords === 0) {
      return 0;
    }
    return Math.min(
      (this.paginator.pageIndex + 1) * this.paginator.pageSize,
      this.totalRecords
    );
  }

  ngOnInit(): void {
    this.loadVehicles();
    this.loadDashboardReport();
  }

  ngOnDestroy(): void {
    this.trendChart?.destroy();
    this.profitChart?.destroy();
    this.unsubscribe$.next();
    this.unsubscribe$.complete();
  }

  loadVehicles(): void {
    if (!this.tenantId || !this.userId) {
      this.vehicleList = [];
      return;
    }

    const roleId =
      typeof this.role === 'number'
        ? this.role
        : UserRole[this.role as keyof typeof UserRole];

    if (!roleId) {
      this.vehicleList = [];
      return;
    }

    this.api.list(`VehicleAssignment/${this.tenantId}/getUserBasedVehicleDropDown/${roleId}/${this.userId}`)
      .pipe(takeUntil(this.unsubscribe$))
      .subscribe({
        next: (response: any) => {
          this.vehicleList = response?.data ?? [];
          this.cdr.detectChanges();
        },
        error: () => {
          this.vehicleList = [];
        }
      });
  }

  applyFilter(): void {
    if (this.filterForm.hasError('dateRangeInvalid')) {
      this.alert.warning('To Date cannot be earlier than From Date');
      return;
    }
    this.loadDashboardReport();
  }

  loadDashboardReport(): void {
    if (!this.tenantId) {
      this.loading.set(false);
      this.summary.set(this.emptySummary());
      this.dataSource.data = [];
      return;
    }

    this.loading.set(true);

    const fromVal = this.filterForm.get('fromDate')?.value;
    const toVal = this.filterForm.get('toDate')?.value;
    const vehicleId = this.filterForm.get('vehicleId')?.value;

    const payload = {
      fromDate: fromVal ? this.dateTimePickerService.startDate(fromVal) : null,
      toDate: toVal ? this.dateTimePickerService.endDate(toVal) : null,
      vehicleId: vehicleId || null
    };

    this.api.create(`Reports/${this.tenantId}/getDashboardReport`, payload)
      .pipe(takeUntil(this.unsubscribe$))
      .subscribe({
        next: (res: any) => {
          if (res?.success === false) {
            this.alert.error(res?.message || 'Failed to load dashboard report');
          }

          const normalized: DashboardSummary = {
            success: res?.success ?? true,
            message: res?.message ?? '',
            totalVehicles: res?.totalVehicles ?? 0,
            activeVehicles: res?.activeVehicles ?? 0,
            totalSpend: res?.totalSpend ?? 0,
            totalReturns: res?.totalReturns ?? 0,
            netProfit: res?.netProfit ?? 0,
            totalDieselLitres: res?.totalDieselLitres ?? 0,
            averageMileage: res?.averageMileage ?? 0,
            totalRecords: res?.totalRecords ?? 0,
            financialTrend: Array.isArray(res?.financialTrend) ? res.financialTrend : [],
            profitDistribution: Array.isArray(res?.profitDistribution) ? res.profitDistribution : [],
            vehicleSummaries: Array.isArray(res?.vehicleSummaries) ? res.vehicleSummaries : []
          };

          this.summary.set(normalized);
          this.dataSource.data = normalized.vehicleSummaries;
          this.loading.set(false);

          this.cdr.detectChanges();

          if (this.paginator) {
            this.paginator.firstPage();
            this.dataSource.paginator = this.paginator;
          }
          if (this.sort) {
            this.dataSource.sort = this.sort;
          }

          this.renderCharts();
          this.cdr.detectChanges();
        },
        error: () => {
          this.alert.error('Failed to load dashboard report');
          const fallback = this.emptySummary();
          this.summary.set(fallback);
          this.dataSource.data = [];
          this.loading.set(false);
          this.cdr.detectChanges();
        }
      });
  }

  private emptySummary(): DashboardSummary {
    return {
      totalVehicles: 0,
      activeVehicles: 0,
      totalSpend: 0,
      totalReturns: 0,
      netProfit: 0,
      totalDieselLitres: 0,
      averageMileage: 0,
      totalRecords: 0,
      financialTrend: [],
      profitDistribution: [],
      vehicleSummaries: []
    };
  }

  changePageSize(size: number): void {
    this.pageSize = size;
    if (this.paginator) {
      this.paginator.pageSize = size;
      this.paginator.firstPage();
      this.dataSource.paginator = this.paginator;
    }
  }

  firstPage(): void {
    this.paginator?.firstPage();
  }

  previousPage(): void {
    this.paginator?.previousPage();
  }

  nextPage(): void {
    this.paginator?.nextPage();
  }

  lastPage(): void {
    if (!this.paginator) return;
    this.paginator.pageIndex = Math.max(this.totalPages - 1, 0);
    this.paginator._changePageSize(this.paginator.pageSize);
  }

  renderCharts(): void {
    const s = this.summary();
    this.trendChart?.destroy();
    this.profitChart?.destroy();
    this.trendChart = undefined;
    this.profitChart = undefined;

    if (!s) return;

    if (this.trendChartRef?.nativeElement && s.financialTrend.length > 0) {
      this.trendChart = new Chart(this.trendChartRef.nativeElement, {
        type: 'bar',
        data: {
          labels: s.financialTrend.map(t => t.label),
          datasets: [
            {
              label: 'Spend',
              data: s.financialTrend.map(t => t.spend),
              backgroundColor: '#ef4444',
              borderRadius: 6,
              maxBarThickness: 38
            },
            {
              label: 'Returns',
              data: s.financialTrend.map(t => t.returns),
              backgroundColor: '#22c55e',
              borderRadius: 6,
              maxBarThickness: 38
            },
            {
              label: 'Profit',
              data: s.financialTrend.map(t => t.profit),
              backgroundColor: '#5d0565',
              borderRadius: 6,
              maxBarThickness: 38
            }
          ]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          plugins: {
            legend: {
              position: 'top',
              labels: {
                color: '#475569',
                usePointStyle: true,
                pointStyle: 'rectRounded',
                padding: 16
              }
            },
            tooltip: {
              callbacks: {
                label: ctx => `${ctx.dataset.label}: ${this.formatInr(Number(ctx.parsed.y ?? 0))}`
              }
            }
          },
          scales: {
            x: {
              ticks: { color: '#64748b' },
              grid: { display: false }
            },
            y: {
              ticks: {
                color: '#64748b',
                callback: val => this.formatInr(Number(val))
              },
              grid: { color: '#f1f5f9' }
            }
          }
        }
      });
    }

    const nonZeroDistribution = s.profitDistribution.filter(p => p.value !== 0);
    if (this.profitChartRef?.nativeElement && nonZeroDistribution.length > 0) {
      const positivePalette = ['#5d0565', '#22c55e', '#7e3285', '#16a34a', '#9f5ea5', '#0ea5e9'];
      const negativePalette = ['#ef4444', '#f97316', '#dc2626', '#fb7185'];
      let posIdx = 0;
      let negIdx = 0;

      const sliceColors = nonZeroDistribution.map(item =>
        item.value >= 0
          ? positivePalette[posIdx++ % positivePalette.length]
          : negativePalette[negIdx++ % negativePalette.length]
      );

      this.profitChart = new Chart(this.profitChartRef.nativeElement, {
        type: 'doughnut',
        data: {
          labels: nonZeroDistribution.map(p => p.label),
          datasets: [
            {
              data: nonZeroDistribution.map(p => Math.abs(p.value)),
              backgroundColor: sliceColors,
              borderColor: '#ffffff',
              borderWidth: 2,
              hoverOffset: 6
            }
          ]
        },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          cutout: '64%',
          plugins: {
            legend: {
              position: 'right',
              labels: {
                color: '#475569',
                usePointStyle: true,
                padding: 14,
                generateLabels: chart => {
                  const data = chart.data;
                  return (data.labels ?? []).map((label, i) => {
                    const item = nonZeroDistribution[i];
                    return {
                      text: `${label} (${this.formatInr(item?.value ?? 0)})`,
                      fillStyle: sliceColors[i],
                      strokeStyle: '#ffffff',
                      lineWidth: 1,
                      hidden: !chart.getDataVisibility(i),
                      index: i
                    };
                  });
                }
              }
            },
            tooltip: {
              callbacks: {
                label: ctx => {
                  const item = nonZeroDistribution[ctx.dataIndex];
                  const val = item?.value ?? 0;
                  const status = val >= 0 ? 'Profit' : 'Loss';
                  return `${item?.label}: ${this.formatInr(val)} (${status})`;
                }
              }
            }
          }
        }
      });
    }
  }

  private formatInr(value: number): string {
    const abs = Math.abs(value);
    const formatted = abs.toLocaleString('en-IN', { maximumFractionDigits: 0 });
    return value < 0 ? `-₹${formatted}` : `₹${formatted}`;
  }
}

function dateRangeValidator(group: AbstractControl): ValidationErrors | null {
  const fromDate = group.get('fromDate')?.value;
  const toDate = group.get('toDate')?.value;

  if (fromDate && toDate) {
    const from = new Date(fromDate);
    const to = new Date(toDate);
    if (to < from) {
      return { dateRangeInvalid: true };
    }
  }
  return null;
}
