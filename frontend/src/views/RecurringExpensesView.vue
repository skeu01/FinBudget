<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue'
import { CalendarDays, Pause, Play, Plus, RotateCcw, X } from '@lucide/vue'
import { financeApi, getApiError } from '../api/client'
import { useHouseholdStore } from '../stores/household'
import type { Category, RecurringExpense, RecurringExpenseFrequency } from '../types/finance'
import { currency, dateLabel } from '../utils/format'
import PageHeader from '../components/PageHeader.vue'
import LoadingState from '../components/LoadingState.vue'
import EmptyState from '../components/EmptyState.vue'
import UiButton from '../components/UiButton.vue'

const household = useHouseholdStore()
const recurringExpenses = ref<RecurringExpense[]>([])
const categories = ref<Category[]>([])
const loading = ref(true)
const saving = ref(false)
const error = ref('')
const modalOpen = ref(false)
const editingId = ref<string | null>(null)
const categoryId = ref('')
const amount = ref<number | null>(null)
const frequency = ref<RecurringExpenseFrequency>('Monthly')
const startDate = ref(localDateString())
const endDate = ref('')
const description = ref('')
const merchant = ref('')
const currencyCode = computed(() => household.activeHousehold?.currencyCode || 'EUR')
const expenseCategories = computed(() => categories.value.filter(category =>
  category.kind.toLowerCase() === 'expense' &&
  (category.isActive || category.id === categoryId.value),
))

const frequencies: { value: RecurringExpenseFrequency; label: string }[] = [
  { value: 'Monthly', label: 'Mensual' },
  { value: 'Quarterly', label: 'Trimestral' },
  { value: 'Semiannual', label: 'Semestral' },
  { value: 'Annual', label: 'Anual' },
]

function localDateString(date = new Date()) {
  const year = date.getFullYear()
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function frequencyLabel(value: RecurringExpenseFrequency) {
  return frequencies.find(item => item.value === value)?.label || value
}

function categoryName(id: string) {
  return categories.value.find(category => category.id === id)?.name || 'Categoría'
}

async function load() {
  const householdId = household.activeHouseholdId
  if (!householdId) {
    recurringExpenses.value = []
    categories.value = []
    loading.value = false
    return
  }

  loading.value = true
  error.value = ''
  try {
    const [recurringResult, categoryResult] = await Promise.all([
      financeApi.recurringExpenses(householdId),
      financeApi.categories(householdId),
    ])
    recurringExpenses.value = recurringResult.data
    categories.value = categoryResult.data
  } catch (cause) {
    error.value = getApiError(cause, 'No se pudieron cargar los gastos recurrentes.')
  } finally {
    loading.value = false
  }
}

watch(() => household.activeHouseholdId, load)
onMounted(load)

function openCreate() {
  editingId.value = null
  categoryId.value = expenseCategories.value.find(category => category.isActive)?.id || ''
  amount.value = null
  frequency.value = 'Monthly'
  startDate.value = localDateString()
  endDate.value = ''
  description.value = ''
  merchant.value = ''
  error.value = ''
  modalOpen.value = true
}

function openEdit(item: RecurringExpense) {
  editingId.value = item.id
  categoryId.value = item.categoryId
  amount.value = item.amount
  frequency.value = item.frequency
  startDate.value = item.startDate.slice(0, 10)
  endDate.value = item.endDate?.slice(0, 10) || ''
  description.value = item.description || ''
  merchant.value = item.merchant || ''
  error.value = ''
  modalOpen.value = true
}

async function save() {
  const householdId = household.activeHouseholdId
  if (!householdId || !categoryId.value || !amount.value || amount.value <= 0 || !startDate.value) {
    error.value = 'Elige una categoría, un importe válido y una fecha de inicio.'
    return
  }
  if (endDate.value && endDate.value < startDate.value) {
    error.value = 'La fecha de fin no puede ser anterior a la fecha de inicio.'
    return
  }

  saving.value = true
  error.value = ''
  try {
    await financeApi.saveRecurringExpense(householdId, {
      categoryId: categoryId.value,
      amount: amount.value,
      currencyCode: currencyCode.value,
      frequency: frequency.value,
      startDate: startDate.value,
      endDate: endDate.value || null,
      description: description.value.trim() || null,
      merchant: merchant.value.trim() || null,
    }, editingId.value || undefined)
    modalOpen.value = false
    await load()
  } catch (cause) {
    error.value = getApiError(cause, 'No se pudo guardar el gasto recurrente.')
  } finally {
    saving.value = false
  }
}

async function changeStatus(item: RecurringExpense, action: 'pause' | 'resume' | 'finish') {
  const householdId = household.activeHouseholdId
  if (!householdId) return
  if (action === 'finish' && !window.confirm('¿Finalizar esta recurrencia? Los gastos ya generados se conservarán.')) return

  error.value = ''
  try {
    if (action === 'pause') await financeApi.pauseRecurringExpense(householdId, item.id)
    else if (action === 'resume') await financeApi.resumeRecurringExpense(householdId, item.id)
    else await financeApi.finishRecurringExpense(householdId, item.id)
    await load()
  } catch (cause) {
    error.value = getApiError(cause, 'No se pudo actualizar la recurrencia.')
  }
}
</script>

<template>
  <div>
    <PageHeader eyebrow="ORGANIZA TUS COMPROMISOS" title="Gastos recurrentes"
      description="Programa gastos mensuales, trimestrales, semestrales o anuales.">
      <UiButton @click="openCreate"><Plus :size="16" /> Nueva recurrencia</UiButton>
    </PageHeader>

    <div v-if="error && !modalOpen" class="inline-error" role="alert">{{ error }}</div>
    <LoadingState v-if="loading" />
    <section v-else-if="!recurringExpenses.length" class="surface recurring-empty">
      <EmptyState title="Aún no tienes gastos recurrentes"
        description="Programa pagos habituales y cada ocurrencia se añadirá a tus gastos sin duplicarse." />
      <UiButton variant="secondary" @click="openCreate"><Plus :size="16" /> Crear recurrencia</UiButton>
    </section>
    <section v-else class="surface table-card recurring-table-card">
      <div class="table-toolbar">
        <div><p class="eyebrow">PROGRAMACIONES DEL HOGAR</p><h2>{{ recurringExpenses.length }} {{ recurringExpenses.length === 1 ? 'recurrencia' : 'recurrencias' }}</h2></div>
      </div>
      <div class="table-wrap">
        <table class="data-table recurring-table">
          <thead><tr><th>GASTO</th><th>CATEGORÍA</th><th>FRECUENCIA</th><th>PRÓXIMA FECHA</th><th>ESTADO</th><th class="text-right">IMPORTE</th><th aria-label="Acciones" /></tr></thead>
          <tbody>
            <tr v-for="item in recurringExpenses" :key="item.id">
              <td><div class="table-detail"><span class="table-icon activity-icon--expense"><CalendarDays :size="16" /></span><span><strong>{{ item.merchant || item.description || 'Gasto recurrente' }}</strong><small>{{ item.description || 'Sin descripción' }}</small></span></div></td>
              <td><span class="category-pill">{{ categoryName(item.categoryId) }}</span></td>
              <td>{{ frequencyLabel(item.frequency) }}</td>
              <td class="muted-cell">{{ item.status !== 'Finished' && item.nextOccurrenceOn ? dateLabel(item.nextOccurrenceOn) : '—' }}</td>
              <td><span class="recurring-status" :class="`recurring-status--${item.status.toLowerCase()}`">{{ item.status === 'Active' ? 'Activa' : item.status === 'Paused' ? 'Pausada' : 'Finalizada' }}</span></td>
              <td class="text-right"><strong class="amount-negative">{{ currency(item.amount, item.currencyCode) }}</strong></td>
              <td>
                <div class="recurring-actions">
                  <button v-if="item.status !== 'Finished'" class="icon-button" :aria-label="`Editar ${item.merchant || item.description || 'recurrencia'}`" @click="openEdit(item)"><span class="edit-glyph">✎</span></button>
                  <button v-if="item.status === 'Active'" class="icon-button" :aria-label="`Pausar ${item.merchant || item.description || 'recurrencia'}`" @click="changeStatus(item, 'pause')"><Pause :size="15" /></button>
                  <button v-if="item.status === 'Paused'" class="icon-button" :aria-label="`Reanudar ${item.merchant || item.description || 'recurrencia'}`" @click="changeStatus(item, 'resume')"><Play :size="15" /></button>
                  <button v-if="item.status !== 'Finished'" class="icon-button row-delete" :aria-label="`Finalizar ${item.merchant || item.description || 'recurrencia'}`" @click="changeStatus(item, 'finish')"><RotateCcw :size="15" /></button>
                </div>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
      <p class="table-footer">Los gastos generados se conservan aunque edites, pauses o finalices la programación.</p>
    </section>

    <div v-if="modalOpen" class="modal-backdrop" @click.self="modalOpen = false">
      <section class="modal-card" role="dialog" aria-modal="true" aria-label="Gasto recurrente">
        <div class="modal-heading"><div><p class="eyebrow">{{ editingId ? 'ACTUALIZAR PROGRAMACIÓN' : 'NUEVA PROGRAMACIÓN' }}</p><h2>{{ editingId ? 'Editar recurrencia' : 'Programar gasto' }}</h2></div><button class="icon-button" aria-label="Cerrar" @click="modalOpen = false"><X :size="19" /></button></div>
        <form class="form-stack" @submit.prevent="save">
          <label class="field-label" for="recurring-amount">Importe por ocurrencia</label>
          <div class="amount-input-wrap"><span>{{ currencyCode }}</span><input id="recurring-amount" v-model.number="amount" type="number" min="0.01" step="0.01" placeholder="0,00" required /></div>
          <label class="field-label" for="recurring-category">Categoría</label>
          <select id="recurring-category" v-model="categoryId" class="input" required><option value="" disabled>Elige una categoría</option><option v-for="category in expenseCategories" :key="category.id" :value="category.id">{{ category.name }}</option></select>
          <label class="field-label" for="recurring-frequency">Frecuencia</label>
          <select id="recurring-frequency" v-model="frequency" class="input"><option v-for="option in frequencies" :key="option.value" :value="option.value">{{ option.label }}</option></select>
          <label class="field-label" for="recurring-start">Fecha de inicio</label><input id="recurring-start" v-model="startDate" type="date" class="input" required />
          <label class="field-label" for="recurring-end">Fecha de fin <span class="optional-label">OPCIONAL</span></label><input id="recurring-end" v-model="endDate" type="date" class="input" :min="startDate" />
          <label class="field-label" for="recurring-merchant">Comercio <span class="optional-label">OPCIONAL</span></label><input id="recurring-merchant" v-model="merchant" class="input" maxlength="160" placeholder="Ej. Alquiler" />
          <label class="field-label" for="recurring-description">Descripción <span class="optional-label">OPCIONAL</span></label><textarea id="recurring-description" v-model="description" class="input transaction-description" maxlength="2000" placeholder="Un detalle para recordar" />
          <p class="field-hint">Cada ocurrencia se añadirá automáticamente a tus gastos en su fecha prevista. Las ocurrencias anteriores no cambiarán al editar esta programación.</p>
          <div v-if="error && modalOpen" class="form-error" role="alert">{{ error }}</div>
          <div class="modal-actions"><UiButton variant="secondary" @click="modalOpen = false">Cancelar</UiButton><UiButton type="submit" :disabled="saving || !expenseCategories.length">{{ saving ? 'Guardando…' : 'Guardar recurrencia' }}</UiButton></div>
        </form>
      </section>
    </div>
  </div>
</template>
