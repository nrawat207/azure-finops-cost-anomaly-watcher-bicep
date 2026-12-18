@description('Azure region for the alert resources.')
param location string

@description('Name prefix shared by all alert resources.')
param namePrefix string

@description('Resource ID of the Application Insights component that receives the custom events.')
param appInsightsId string

@description('Email addresses notified when an alert fires. Leave empty to create the action group without receivers.')
param alertEmailAddresses array = []

@description('Alert when the total estimated monthly savings of one scan run reaches this USD amount.')
param totalSavingsThresholdUsd int = 500

@description('Alert when a single finding is estimated at or above this USD amount per month.')
param singleFindingThresholdUsd int = 100

@description('Resource tags applied to the alert resources.')
param tags object

resource actionGroup 'Microsoft.Insights/actionGroups@2023-01-01' = {
  name: '${namePrefix}-ag'
  location: 'global'
  tags: tags
  properties: {
    groupShortName: 'FinOps'
    enabled: true
    emailReceivers: [for (email, i) in alertEmailAddresses: {
      name: 'finops-email-${i}'
      emailAddress: email
      useCommonAlertSchema: true
    }]
  }
}

resource totalSavingsRule 'Microsoft.Insights/scheduledQueryRules@2023-03-15-preview' = {
  name: '${namePrefix}-alert-total-savings'
  location: location
  tags: tags
  properties: {
    displayName: 'FinOps: total estimated monthly savings threshold'
    description: 'Fires when a scan run reports total estimated monthly savings at or above the configured threshold.'
    enabled: true
    severity: 2
    scopes: [
      appInsightsId
    ]
    evaluationFrequency: 'PT1H'
    windowSize: 'PT6H'
    muteActionsDuration: 'PT12H'
    criteria: {
      allOf: [
        {
          query: 'customEvents | where name == "FinOpsScanSummary" | extend total = todouble(customDimensions.totalEstimatedMonthlySavingsUsd) | where total >= ${totalSavingsThresholdUsd} | project timestamp, total'
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 0
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    actions: {
      actionGroups: [
        actionGroup.id
      ]
    }
  }
}

resource singleFindingRule 'Microsoft.Insights/scheduledQueryRules@2023-03-15-preview' = {
  name: '${namePrefix}-alert-single-finding'
  location: location
  tags: tags
  properties: {
    displayName: 'FinOps: high-cost single finding'
    description: 'Fires when an individual waste finding is estimated at or above the configured monthly USD amount.'
    enabled: true
    severity: 3
    scopes: [
      appInsightsId
    ]
    evaluationFrequency: 'PT1H'
    windowSize: 'PT6H'
    muteActionsDuration: 'PT12H'
    criteria: {
      allOf: [
        {
          query: 'customEvents | where name == "FinOpsFinding" | extend cost = todouble(customDimensions.estimatedMonthlyCostUsd) | where cost >= ${singleFindingThresholdUsd} | project timestamp, cost, category = tostring(customDimensions.category), resourceName = tostring(customDimensions.name)'
          timeAggregation: 'Count'
          operator: 'GreaterThan'
          threshold: 0
          failingPeriods: {
            numberOfEvaluationPeriods: 1
            minFailingPeriodsToAlert: 1
          }
        }
      ]
    }
    actions: {
      actionGroups: [
        actionGroup.id
      ]
    }
  }
}

@description('Resource ID of the action group.')
output actionGroupId string = actionGroup.id
