import { expect, test } from '@playwright/test'

const syncJob = {
  id: 'e2e-sync-job',
  status: 'Processing',
  attempts: 1,
  createdAtUtc: '2026-01-01T00:00:00Z',
  completedAtUtc: null,
  lastError: null,
}

test('mantém o estado de sincronização visível em todas as telas durante o scroll', async ({ page }) => {
  await page.setViewportSize({ width: 1280, height: 520 })
  await page.route('**/api/v1/integrations/pluggy/status', (route) =>
    route.fulfill({
      json: {
        demoMode: false,
        configured: true,
        credentialConfigured: true,
        connections: 1,
        maxConnections: 5,
        error: null,
      },
    }),
  )
  await page.route('**/api/v1/sync-jobs', (route) => route.fulfill({ status: 202, json: syncJob }))
  await page.route('**/api/v1/sync-jobs/*', (route) => route.fulfill({ json: syncJob }))

  await page.goto('/')
  await page.getByRole('button', { name: 'Atualizar dados' }).click()
  const progressCard = page.locator('.sync-progress-card')
  await expect(progressCard).toBeVisible()

  for (const screen of ['Visão geral', 'Compras parceladas', 'Instituições', 'Relatórios', 'Faturas']) {
    await page.getByRole('button', { name: screen, exact: true }).click()
    await expect(page.getByRole('heading', { level: 1, name: screen })).toBeVisible()
    await expect(progressCard).toBeVisible()
  }

  await page.getByRole('button', { name: 'Compras parceladas', exact: true }).click()
  await expect(page.locator('.installment-card-grid')).toBeVisible()
  await page.evaluate(() => window.scrollTo(0, document.documentElement.scrollHeight))
  await expect.poll(() => page.evaluate(() => window.scrollY)).toBeGreaterThan(0)

  const cardBounds = await progressCard.boundingBox()
  expect(cardBounds).not.toBeNull()
  expect(Math.abs(cardBounds!.y + cardBounds!.height / 2 - 260)).toBeLessThan(2)
})
