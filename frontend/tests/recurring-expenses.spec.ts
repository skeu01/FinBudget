import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'

const mocks = vi.hoisted(() => ({
  recurringExpenses: vi.fn(),
  categories: vi.fn(),
  saveRecurringExpense: vi.fn(),
}))

vi.mock('../src/api/client', () => ({
  financeApi: {
    recurringExpenses: mocks.recurringExpenses,
    categories: mocks.categories,
    saveRecurringExpense: mocks.saveRecurringExpense,
  },
  getApiError: (_error: unknown, fallback: string) => fallback,
}))

vi.mock('../src/stores/household', () => ({
  useHouseholdStore: () => ({
    activeHouseholdId: 'household-1',
    activeHousehold: { currencyCode: 'EUR' },
  }),
}))

import RecurringExpensesView from '../src/views/RecurringExpensesView.vue'

describe('recurring expenses view', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    mocks.recurringExpenses.mockResolvedValue({ data: [] })
    mocks.categories.mockResolvedValue({
      data: [{ id: 'housing', name: 'Vivienda', kind: 'Expense', isActive: true }],
    })
    mocks.saveRecurringExpense.mockResolvedValue({ data: {} })
  })

  it('creates a quarterly recurring expense for the selected household', async () => {
    const wrapper = mount(RecurringExpensesView, {
      global: { stubs: { LoadingState: true, EmptyState: true } },
    })
    await flushPromises()

    await wrapper.get('.recurring-empty button').trigger('click')
    await wrapper.get('#recurring-amount').setValue('850')
    await wrapper.get('#recurring-category').setValue('housing')
    await wrapper.get('#recurring-frequency').setValue('Quarterly')
    await wrapper.get('#recurring-start').setValue('2026-01-31')
    await wrapper.get('#recurring-merchant').setValue('Arrendador')
    await wrapper.get('form').trigger('submit')
    await flushPromises()

    expect(mocks.saveRecurringExpense).toHaveBeenCalledWith('household-1', {
      categoryId: 'housing',
      amount: 850,
      currencyCode: 'EUR',
      frequency: 'Quarterly',
      startDate: '2026-01-31',
      endDate: null,
      description: null,
      merchant: 'Arrendador',
    }, undefined)
    wrapper.unmount()
  })
})
