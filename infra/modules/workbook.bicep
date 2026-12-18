@description('Azure region for the workbook resource.')
param location string

@description('Display name of the workbook.')
param workbookDisplayName string = 'FinOps Cost Anomaly Watcher'

@description('Resource ID of the Application Insights component the workbook queries.')
param appInsightsId string

@description('Resource tags applied to the workbook.')
param tags object

var workbookItems = [
  {
    type: 1
    content: {
      json: '## FinOps Cost Anomaly Watcher\nEstimated monthly waste from the daily scan. Figures are estimates in USD.'
    }
    name: 'header'
  }
  {
    type: 3
    content: {
      version: 'KqlItem/1.0'
      query: 'customEvents | where name == "FinOpsScanSummary" | extend total = todouble(customDimensions.totalEstimatedMonthlySavingsUsd) | project timestamp, total | order by timestamp asc'
      size: 0
      title: 'Estimated monthly savings over time'
      queryType: 0
      resourceType: 'microsoft.insights/components'
      visualization: 'timechart'
    }
    name: 'trend'
  }
  {
    type: 3
    content: {
      version: 'KqlItem/1.0'
      query: 'customEvents | where name == "FinOpsFinding" | extend category = tostring(customDimensions.category), cost = todouble(customDimensions.estimatedMonthlyCostUsd) | summarize EstimatedMonthlyUsd = sum(cost), Findings = count() by category | order by EstimatedMonthlyUsd desc'
      size: 0
      title: 'Waste by category'
      queryType: 0
      resourceType: 'microsoft.insights/components'
      visualization: 'barchart'
    }
    name: 'by-category'
  }
  {
    type: 3
    content: {
      version: 'KqlItem/1.0'
      query: 'customEvents | where name == "FinOpsFinding" | extend subscriptionId = tostring(customDimensions.subscriptionId), cost = todouble(customDimensions.estimatedMonthlyCostUsd) | summarize EstimatedMonthlyUsd = sum(cost), Findings = count() by subscriptionId | order by EstimatedMonthlyUsd desc'
      size: 0
      title: 'Waste by subscription'
      queryType: 0
      resourceType: 'microsoft.insights/components'
      visualization: 'table'
    }
    name: 'by-subscription'
  }
]

resource workbook 'Microsoft.Insights/workbooks@2022-04-01' = {
  name: guid(resourceGroup().id, workbookDisplayName)
  location: location
  kind: 'shared'
  tags: tags
  properties: {
    displayName: workbookDisplayName
    category: 'workbook'
    sourceId: appInsightsId
    serializedData: string({
      version: 'Notebook/1.0'
      items: workbookItems
      '$schema': 'https://github.com/Microsoft/Application-Insights-Workbooks/blob/master/schema/workbook.json'
    })
  }
}

@description('Resource ID of the workbook.')
output workbookId string = workbook.id
