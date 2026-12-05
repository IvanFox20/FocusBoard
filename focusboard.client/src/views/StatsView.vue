<script setup lang="ts">
import { computed, onMounted, watch } from 'vue'
import VChart from 'vue-echarts'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { BarChart } from 'echarts/charts'
import {
    GridComponent,
    LegendComponent,
    TooltipComponent,
} from 'echarts/components'
import { useStatsStore } from '@/stores/stats'
import { useSettingsStore } from '@/stores/settings'
import type { StatsPeriod } from '@/types'
import { STATS_PERIOD_LABELS } from '@/types'

use([
    CanvasRenderer,
    BarChart,
    GridComponent,
    TooltipComponent,
    LegendComponent,
])

const store = useStatsStore()
const settingsStore = useSettingsStore()

onMounted(() => store.fetch())

watch(
    () => settingsStore.settings?.weekStartDay,
    () => store.fetch(),
)

function setPeriod(p: StatsPeriod) {
    if (store.period === p) return
    store.fetch(p)
}

function formatSeconds(s: number): string {
    if (!s || s < 1) return '0 мин'
    const h = Math.floor(s / 3600)
    const m = Math.floor((s % 3600) / 60)
    if (h === 0) return `${m} мин`
    if (m === 0) return `${h} ч`
    return `${h} ч ${m} мин`
}

function formatHours(seconds: number): string {
    if (!seconds || seconds < 1) return '0 ч'
    const h = seconds / 3600
    if (h < 1) return `${Math.round(seconds / 60)} мин`
    return `${h.toFixed(1)} ч`
}

const chartOption = computed(() => {
    if (!store.current || store.current.buckets.length === 0) return null

    // Собрать все проекты за период (в порядке появления, потом сортировка по убыванию времени)
    const projectTotals = new Map<number | null, { name: string; color: string; total: number }>()
    for (const bucket of store.current.buckets) {
      for (const seg of bucket.segments) {
        const existing = projectTotals.get(seg.projectId)
        if (existing) existing.total += seg.seconds
        else projectTotals.set(seg.projectId, {
          name: seg.projectName,
          color: seg.projectColor,
          total: seg.seconds,
        })
      }
    }

    // Отсортировать по убыванию общего времени — крупные проекты "снизу"
    const orderedProjects = [...projectTotals.entries()]
      .sort((a, b) => a[1].total - b[1].total)
      .map(([id, info]) => ({ id, ...info }))

    const categories = store.current.buckets.map((b) => b.label)

    const series = orderedProjects.map((p) => ({
      name: p.name,
      type: 'bar' as const,
      stack: 'total',
      itemStyle: { color: p.color },
      emphasis: { focus: 'series' as const },
      data: store.current!.buckets.map((b) => {
        const seg = b.segments.find((s) => s.projectId === p.id)
        return seg ? seg.seconds : 0
      }),
    }))

    return {
      grid: { left: 50, right: 30, top: 40, bottom: 60 },
      tooltip: {
        trigger: 'axis' as const,
        axisPointer: { type: 'shadow' as const },
        formatter: (params: any) => {
          const items = Array.isArray(params) ? params : [params]
          const total = items.reduce((sum: number, p: any) => sum + (p.value || 0), 0)
          const lines = items
            .filter((p: any) => p.value > 0)
            .map(
              (p: any) => `
                <div style="display:flex;align-items:center;gap:8px;padding:2px 0">
                  <span style="display:inline-block;width:10px;height:10px;background:${p.color};border-radius:2px"></span>
                  <span style="flex:1">${p.seriesName}</span>
                  <strong>${formatSeconds(p.value)}</strong>
                </div>
              `,
            )
            .join('')
          return `
            <div style="font-size:12px">
              <div style="font-weight:600;margin-bottom:6px;padding-bottom:4px;border-bottom:1px solid #e5e7eb">
                ${items[0]?.axisValue ?? ''} — ${formatSeconds(total)}
              </div>
              ${lines || '<div style="color:#9ca3af">Нет данных</div>'}
            </div>
          `
        },
      },
      legend: {
        bottom: 10,
        type: 'scroll' as const,
        itemGap: 12,
        textStyle: { fontSize: 11 },
      },
      xAxis: {
        type: 'category' as const,
        data: categories,
        axisLabel: { fontSize: 12, color: '#475569' },
        axisTick: { show: false },
        axisLine: { lineStyle: { color: '#e2e8f0' } },
      },
      yAxis: {
        type: 'value' as const,
        axisLabel: {
          fontSize: 11,
          color: '#64748b',
          formatter: (val: number) => formatHours(val),
        },
        splitLine: { lineStyle: { color: '#f1f5f9' } },
      },
      series,
    }
})
</script>

<template>
  <div class="stats-view">
    <div class="container">
      <header>
        <h1>Статистика</h1>
        <div class="period-switch">
          <button v-for="(label, period) in STATS_PERIOD_LABELS"
                  :key="period"
                  :class="{ active: store.period === period }"
                  :disabled="store.loading"
                  @click="setPeriod(period as StatsPeriod)">
            {{ label }}
          </button>
        </div>
      </header>

      <p v-if="store.error" class="status error">{{ store.error }}</p>

      <template v-if="store.current">
        <div class="kpi-grid">
          <div class="kpi-card">
            <div class="kpi-icon">🔥</div>
            <div class="kpi-value">{{ store.current.dayStreak }}</div>
            <div class="kpi-label">Дней подряд</div>
          </div>

          <div class="kpi-card">
            <div class="kpi-icon">📅</div>
            <div class="kpi-value">{{ store.current.daysAccessed }}</div>
            <div class="kpi-label">Всего дней</div>
          </div>

          <div class="kpi-card">
            <div class="kpi-icon">⏱</div>
            <div class="kpi-value">{{ formatHours(store.current.totalFocusSeconds) }}</div>
            <div class="kpi-label">За {{ STATS_PERIOD_LABELS[store.period].toLowerCase() }}</div>
          </div>
        </div>

        <div class="chart-card">
          <h2>Время по проектам</h2>
          <p v-if="store.loading" class="status">Загрузка…</p>
          <p v-else-if="!chartOption || store.current.totalFocusSeconds === 0"
             class="status">
            Нет данных за этот период.
          </p>
          <VChart v-else
                  class="chart"
                  :option="chartOption"
                  autoresize />
        </div>
      </template>

      <p v-else-if="store.loading" class="status">Загрузка…</p>
    </div>
  </div>
</template>

<style scoped>
  .stats-view {
    width: 100%;
    height: 100%;
    overflow-y: auto;
  }

  .container {
    width: 100%;
    max-width: 1100px;
    margin: 0 auto;
    padding: 1.5rem 2rem;
  }

  header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 1.5rem;
    gap: 1rem;
    flex-wrap: wrap;
  }

  h1 {
    margin: 0;
    font-size: 1.5rem;
  }

  .period-switch {
    display: flex;
    gap: 0.25rem;
    background: #f1f5f9;
    padding: 0.25rem;
    border-radius: 6px;
  }

    .period-switch button {
      padding: 0.375rem 0.875rem;
      border: none;
      background: transparent;
      color: #64748b;
      cursor: pointer;
      font-size: 0.8125rem;
      font-family: inherit;
      border-radius: 4px;
      font-weight: 500;
      transition: background 0.15s, color 0.15s;
    }

      .period-switch button:hover:not(:disabled):not(.active) {
        background: #e2e8f0;
      }

      .period-switch button.active {
        background: #ffffff;
        color: #1e293b;
        box-shadow: 0 1px 2px rgba(0, 0, 0, 0.05);
      }

      .period-switch button:disabled {
        opacity: 0.6;
        cursor: not-allowed;
      }

  .kpi-grid {
    display: grid;
    grid-template-columns: repeat(3, 1fr);
    gap: 1rem;
    margin-bottom: 1.5rem;
  }

  .kpi-card {
    background: #ffffff;
    border: 1px solid #e2e8f0;
    border-radius: 8px;
    padding: 1.25rem;
    display: flex;
    flex-direction: column;
    gap: 0.25rem;
  }

  .kpi-icon {
    font-size: 1.5rem;
    margin-bottom: 0.25rem;
  }

  .kpi-value {
    font-size: 1.75rem;
    font-weight: 700;
    color: #1e293b;
    font-variant-numeric: tabular-nums;
    line-height: 1.2;
  }

  .kpi-label {
    font-size: 0.8125rem;
    color: #64748b;
  }

  .chart-card {
    background: #ffffff;
    border: 1px solid #e2e8f0;
    border-radius: 8px;
    padding: 1.25rem 1.5rem;
  }

    .chart-card h2 {
      margin: 0 0 1rem;
      font-size: 1rem;
      font-weight: 600;
      color: #1e293b;
    }

  .chart {
    width: 100%;
    height: 400px;
  }

  .status {
    padding: 1rem;
    text-align: center;
    color: #64748b;
  }

    .status.error {
      color: #dc2626;
    }

  @media (max-width: 700px) {
    .kpi-grid {
      grid-template-columns: 1fr;
    }

    .chart {
      height: 320px;
    }
  }
</style>
