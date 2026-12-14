import { DatePipe, DecimalPipe, formatDate } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { RouterLink } from '@angular/router';
import { ChartConfiguration } from 'chart.js';
import { BaseChartDirective } from 'ng2-charts';
import { DashboardApi } from '../../core/api/dashboard.api';
import { DashboardResponse } from '../../core/models/dashboard.models';
import { describeError } from '../../core/ui/error-messages';
import { PRIORITY_COLORS } from '../../core/ui/labels';
import { ThemeService } from '../../core/ui/theme.service';
import { EmptyState, ErrorState } from '../../shared/states';

interface KpiCard {
  label: string;
  value: string;
  icon: string;
  hint: string;
  tone: 'primary' | 'tertiary' | 'success' | 'neutral' | 'danger';
  link?: string;
  queryParams?: Record<string, string>;
}

interface ChartPalette {
  text: string;
  grid: string;
  line: string;
  lineFill: string;
  open: string;
  resolved: string;
  surface: string;
}

const LIGHT_PALETTE: ChartPalette = {
  text: '#44474e',
  grid: 'rgba(0, 0, 0, 0.08)',
  line: '#1e6ad8',
  lineFill: 'rgba(30, 106, 216, 0.12)',
  open: '#f59e0b',
  resolved: '#16a34a',
  surface: '#ffffff',
};

const DARK_PALETTE: ChartPalette = {
  text: '#c4c6d0',
  grid: 'rgba(255, 255, 255, 0.08)',
  line: '#8ab4f8',
  lineFill: 'rgba(138, 180, 248, 0.15)',
  open: '#fbbf24',
  resolved: '#4ade80',
  surface: '#1b1b1f',
};

@Component({
  selector: 'app-dashboard-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    BaseChartDirective,
    DatePipe,
    DecimalPipe,
    EmptyState,
    ErrorState,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    RouterLink,
  ],
  templateUrl: './dashboard.page.html',
  styleUrl: './dashboard.page.scss',
})
export class DashboardPage {
  private readonly dashboardApi = inject(DashboardApi);
  private readonly theme = inject(ThemeService);

  protected readonly dashboard = rxResource({ stream: () => this.dashboardApi.get() });
  protected readonly errorMessage = computed(() => describeError(this.dashboard.error()));
  protected readonly data = computed(() => (this.dashboard.hasValue() ? this.dashboard.value() : undefined));
  private readonly palette = computed(() => (this.theme.isDark() ? DARK_PALETTE : LIGHT_PALETTE));

  protected readonly kpiCards = computed(() => {
    const data = this.data();
    return data ? buildKpiCards(data) : [];
  });

  protected readonly hasTickets = computed(() => {
    const data = this.data();
    return !!data && data.ticketsCreatedPerDay.some((day) => day.count > 0);
  });

  protected readonly createdPerDayChart = computed<ChartConfiguration<'line'>>(() => {
    const data = this.data();
    const palette = this.palette();
    const days = data?.ticketsCreatedPerDay ?? [];
    return {
      type: 'line',
      data: {
        labels: days.map((day) => formatDate(day.date, 'MMM d', 'en-US')),
        datasets: [
          {
            label: 'Tickets created',
            data: days.map((day) => day.count),
            borderColor: palette.line,
            backgroundColor: palette.lineFill,
            pointBackgroundColor: palette.line,
            pointRadius: 2,
            tension: 0.3,
            cubicInterpolationMode: 'monotone',
            fill: true,
          },
        ],
      },
      options: {
        ...baseOptions(palette),
        plugins: { legend: { display: false } },
        scales: cartesianScales(palette),
      },
    };
  });

  protected readonly byPriorityChart = computed<ChartConfiguration<'doughnut'>>(() => {
    const data = this.data();
    const palette = this.palette();
    const priorities = data?.ticketsByPriority ?? [];
    return {
      type: 'doughnut',
      data: {
        labels: priorities.map((item) => item.priority),
        datasets: [
          {
            data: priorities.map((item) => item.count),
            backgroundColor: priorities.map((item) => PRIORITY_COLORS[item.priority]),
            borderColor: palette.surface,
            borderWidth: 2,
          },
        ],
      },
      options: {
        ...baseOptions(palette),
        cutout: '62%',
        plugins: { legend: { position: 'bottom', labels: { color: palette.text, usePointStyle: true } } },
      },
    };
  });

  protected readonly byAgentChart = computed<ChartConfiguration<'bar'>>(() => {
    const data = this.data();
    const palette = this.palette();
    const agents = data?.ticketsByAgent ?? [];
    return {
      type: 'bar',
      data: {
        labels: agents.map((agent) => agent.agentName),
        datasets: [
          { label: 'Open / in progress', data: agents.map((agent) => agent.open), backgroundColor: palette.open, borderRadius: 4 },
          { label: 'Resolved', data: agents.map((agent) => agent.resolved), backgroundColor: palette.resolved, borderRadius: 4 },
        ],
      },
      options: {
        ...baseOptions(palette),
        indexAxis: 'y',
        plugins: { legend: { position: 'bottom', labels: { color: palette.text, usePointStyle: true } } },
        scales: {
          x: { stacked: true, beginAtZero: true, ticks: { color: palette.text, precision: 0 }, grid: { color: palette.grid } },
          y: { stacked: true, ticks: { color: palette.text }, grid: { display: false } },
        },
      },
    };
  });

  protected reload(): void {
    this.dashboard.reload();
  }
}

function buildKpiCards(data: DashboardResponse): KpiCard[] {
  const kpis = data.kpis;
  return [
    {
      label: 'Open tickets',
      value: String(kpis.openTickets),
      icon: 'inbox',
      hint: 'Waiting for a first response',
      tone: 'primary',
      link: '/tickets',
      queryParams: { status: 'Open' },
    },
    {
      label: 'In progress',
      value: String(kpis.inProgressTickets),
      icon: 'autorenew',
      hint: 'Currently being worked on',
      tone: 'tertiary',
      link: '/tickets',
      queryParams: { status: 'InProgress' },
    },
    {
      label: 'Resolved (7 days)',
      value: String(kpis.resolvedLast7Days),
      icon: 'task_alt',
      hint: 'Resolved in the last 7 days',
      tone: 'success',
    },
    {
      label: 'Avg. resolution',
      value: kpis.averageResolutionHours === null ? '—' : `${kpis.averageResolutionHours.toFixed(1)} h`,
      icon: 'schedule',
      hint: `Across tickets resolved in the last ${data.periodDays} days`,
      tone: 'neutral',
    },
    {
      label: 'SLA breaches',
      value: String(kpis.slaBreaches),
      icon: 'warning',
      hint: `Created in the last ${data.periodDays} days and past their SLA`,
      tone: 'danger',
    },
  ];
}

function baseOptions(palette: ChartPalette) {
  return {
    responsive: true,
    maintainAspectRatio: false,
    color: palette.text,
  };
}

function cartesianScales(palette: ChartPalette) {
  return {
    x: { ticks: { color: palette.text, maxRotation: 0, autoSkipPadding: 12 }, grid: { display: false } },
    y: { beginAtZero: true, ticks: { color: palette.text, precision: 0 }, grid: { color: palette.grid } },
  };
}
