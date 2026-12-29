import { readFile } from 'node:fs/promises'
import { expect, test } from '@playwright/test'

test('exporta automaticamente um CSV filtrado pela instituição escolhida', async ({ page }, testInfo) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Relatórios' }).click()
  await expect(page.getByRole('heading', { level: 1, name: 'Relatórios' })).toBeVisible()

  const institutionSelect = page.getByLabel('Instituição do relatório')
  await expect(institutionSelect.locator('option')).toHaveCount(3)
  await institutionSelect.selectOption({ label: 'Banco Aurora' })
  await page.getByLabel('Formato do relatório').selectOption('csv')

  const month = await page.getByLabel('Mês da fatura').inputValue()
  const reportRequestPromise = page.waitForRequest((request) =>
    request.url().endsWith('/api/v1/reports') && request.method() === 'POST',
  )
  const downloadPromise = page.waitForEvent('download')
  await page.getByRole('button', { name: 'Gerar relatório' }).click()

  const reportRequest = await reportRequestPromise
  expect(reportRequest.postDataJSON()).toEqual({ month, format: 'csv', institutionBank: 'Banco Aurora' })

  const download = await downloadPromise
  expect(download.suggestedFilename()).toMatch(/^relatorio-faturas-\d{4}-\d{2}\.csv$/)
  const filePath = testInfo.outputPath(download.suggestedFilename())
  await download.saveAs(filePath)

  const csv = await readFile(filePath, 'utf8')
  expect(csv).toContain('Banco Aurora')
  expect(csv).not.toContain('Banco Horizonte')
})
