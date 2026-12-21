import { DateTime, Interval } from "luxon"
import { ListItemBag } from "@Obsidian/ViewModels/Utility/listItemBag"
import { ContentChannelItemBag } from "src/Plugins/ViewModels/contentChannelItemBag"
import { DefinedValueBag } from "src/Plugins/ViewModels/definedValueBag"
import helper from "../../EventDashboard/Helpers/helper"

const rules = {
  required: (value: any, key: string) => {
    if(typeof value === 'string') {
      if(value.includes("{")) {
        let obj = JSON.parse(value)
        return obj.value != '' || `${key} is required`
      } 
    } 
    return !!value || `${key} is required`
  },
  timeIsValid:(startTime: string, endTime: string, isStart: boolean) => {
    if(startTime && endTime) {
      let start = DateTime.fromFormat(startTime, 'HH:mm:ss')
      let end = DateTime.fromFormat(endTime, 'HH:mm:ss')
      let span = end.plus({ minutes: 1 })
      let interval = Interval.fromDateTimes(end, span)
      if(interval.isAfter(start)) {
        return true
      }
      if(isStart) {
        return `Start Time must be before ${end.toFormat('hh:mm a')}`
      } else {
        return `End Time must be after ${start.toFormat('hh:mm a')}`
      }
    }
  },
  attendance: (value: number, rooms: string, locs: Array<any>, key: string) => {
    if(rooms) {
      let selectedRooms = JSON.parse(rooms)
      if(selectedRooms && selectedRooms.value) {
          let roomGuids = selectedRooms.value.split(',')
          let locations = locs?.filter((l: any) => {
              return roomGuids.includes(l.guid)
          })
          if(locations && locations.length > 0) {
              let capacity = locations.map((l: any) => {
                  if(l.attributeValues?.Capacity.value) {
                      return parseInt(l.attributeValues.Capacity.value)
                  }
                  return 0
              }).reduce((partialSum: any, a: any) => partialSum + a, 0)
              return value <= capacity || `${key} cannot exceed ${capacity}`
          } else {
              return true
          }
      }
    }
    return true
  },
  largeEventSecurity: (attendance: number, needsOps: string, needsSecurity: string, isSuperUser: boolean | undefined) => {
    if(attendance >= 200) {
      if(!isSuperUser) {
        return `Events expecting 200 or more people are required to have security personnel, please ask your ministry's event admin to submit your request`
      }
      if(needsOps == 'False' || needsSecurity == 'False') {
        return `Events expecting 200 or more people are required to have security personnel`
      }
    }
    return true
  },
  maxRegistration: (value: number, rooms: string | undefined, locs: Array<any>, key: string | null | undefined, hasOnline: boolean) => {
    if(rooms) {
      let selectedRooms = JSON.parse(rooms)
      if(selectedRooms && selectedRooms.value) {
          let roomGuids = selectedRooms.value.split(',')
          let locations = locs?.filter((l: any) => {
              return roomGuids.includes(l.guid)
          })
          if(locations && locations.length > 0 && !hasOnline) {
              let capacity = locations.map((l: any) => {
                  if(l.attributeValues?.Capacity.value) {
                      return parseInt(l.attributeValues.Capacity.value)
                  }
                  return 0
              }).reduce((partialSum: any, a: any) => partialSum + a, 0)
              return value <= capacity || `${key} cannot exceed ${capacity}`
          } else {
              return true
          }
      }
    }
    return true
  },
  nonNegativeNumber: (value: string, key: string) => {
    if(value) {
      let amt = parseFloat(value)
      if(amt < 0) {
        return `${key} cannot be a negative number.`
      }
    }
    return true
  },
  drinkTimeRequired: (value: string, drinkStr: string, key: string) => {
    if(drinkStr != '') {
      let drinks = JSON.parse(drinkStr)
      if(drinks && drinks.value) {
        let selected = drinks.value.split(',')
        if(selected.length > 0) {
          //Required
          return !!value || `${key} is required`
        }
      }
    }
    return true
  },
  timeCannotBeAfterEvent: (value: string, endTime: string, key: string) => {
    if(value && endTime) {
      let time = DateTime.fromFormat(value, "HH:mm:ss")
      let end = DateTime.fromFormat(endTime, "HH:mm:ss")
      let span = end.minus({ minutes: 1 })
      let interval = Interval.fromDateTimes(span, end)
      if(interval.isBefore(time)) {
        return `${key} must be before ${end.toFormat("hh:mm a")}`
      }
    }
    return true
  },
  charLimit: (value: string, limit: number, key: string, isList: boolean, separator: string) => {
    let checkVals = [] as string[]
    let errorVals = [] as string[]
    if(value && value != '') {
      if(isList) {
        if(separator) {
          checkVals = value.split(separator)
        } else {
          checkVals = JSON.parse(value)
        }
      } else {
        checkVals.push(value)
      }
      for(let i = 0; i < checkVals.length; i++) {
        if(checkVals[i].length > limit) {
          errorVals.push(checkVals[i])
        }
      }
      if(errorVals.length > 0) {
        return `${key} cannot exceed a length of ${limit} characters. (${errorVals.join(', ')})`
      }
    }
    return true
  },
  nonASCII: (value: string, key: string, isList: boolean, separator: string) => {
    let checkVals = [] as string[]
    let errorVals = [] as string[]
    if(value && value != '') {
      if(isList) {
        if(separator) {
          checkVals = value.split(separator)
        } else {
          checkVals = JSON.parse(value)
        }
      } else {
        checkVals.push(value)
      }
      for(let i = 0; i < checkVals.length; i++) {
        if(/[^\x00-\x7F]/.test(checkVals[i])) {
          errorVals.push(checkVals[i])
        }
      }
      if(errorVals.length > 0) {
        return `${key} can only contain ACSII characters. (${errorVals.join(', ')})`
      }
    }
    return true
  },
  securityMinimumHours:(start: string, end: string) => {
    if(start && end) {
      let startTime = DateTime.fromFormat(start, "HH:mm:ss")
      let endTime = DateTime.fromFormat(end, "HH:mm:ss")
      let interval = Interval.fromDateTimes(startTime, endTime)
      let hours = interval.length('hours')
      if(hours < 3) {
        return 'Security personnel must be hired for a minimum of 3 hours'
      }
    }
    return true
  },
  dateCannotBeAfterEvent: (value: string, endDate: string, key: string) =>  {
    if(value && endDate) {
      let date = DateTime.fromFormat(`${value} 00:00:00`, "yyyy-MM-dd HH:mm:ss")
      let end = DateTime.fromFormat(`${endDate} 23:58:59`, "yyyy-MM-dd HH:mm:ss")
      let span = end.minus({ minutes: 1 })
      let interval = Interval.fromDateTimes(span, end)
      if(interval.isBefore(date)) {
        return `${key} must be before ${end.toFormat("MM/dd/yyyy")}`
      }
    }
    return true
  },
  pubStartIsValid: (value: string, end: string, minPubStartDate: string, maxPubStartDate: string) => {
    if(value && end) {
      // let startDt = DateTime.fromFormat(value, "yyyy-MM-dd")
      // let endDt = DateTime.fromFormat(end, "yyyy-MM-dd")
      let startDt = helper.dateFromString(value)
      let endDt = helper.dateFromString(end)
      let duration = Interval.fromDateTimes(startDt, endDt)
      let days = duration.count('days')
      if(days < 21) {
        return 'Publicity must run for a minimum of 3 weeks'
      }
      if(minPubStartDate) {
        // let minStartDt = DateTime.fromFormat(minPubStartDate, "yyyy-MM-dd")
        let minStartDt = helper.dateFromString(minPubStartDate)
        if(startDt < minStartDt) {
          return `Publicity cannot start before ${minStartDt.toFormat("MM/dd/yyyy")}`
        }
      }
      if(maxPubStartDate) {
        // let maxStartDt = DateTime.fromFormat(maxPubStartDate, "yyyy-MM-dd")
        let maxStartDt = helper.dateFromString(maxPubStartDate)
        if(startDt > maxStartDt) {
          return `Publicity cannot start after ${maxStartDt.toFormat("MM/dd/yyyy")}`
        }
      }
    }
    return true
  },
  pubEndIsValid: (value: string, start: string, eventDates: string, minPubEndDate: string, maxPubEndDate: string) => {
    if(value && start) {
      // let startDt = DateTime.fromFormat(start, "yyyy-MM-dd")
      // let endDt = DateTime.fromFormat(value, "yyyy-MM-dd")
      let startDt = helper.dateFromString(start)
      let endDt = helper.dateFromString(value)
      let duration = Interval.fromDateTimes(startDt, endDt)
      let days = duration.count('days')
      if(days < 21) {
        return 'Publicity must run for a minimum of 3 weeks'
      }
      if(minPubEndDate) {
        // let minEndDt = DateTime.fromFormat(minPubEndDate, "yyyy-MM-dd")
        let minEndDt = helper.dateFromString(minPubEndDate)
        if(endDt < minEndDt) {
          return `Publicity cannot end before ${minEndDt.toFormat("MM/dd/yyyy")}`
        }
      }
      if(maxPubEndDate) {
        // let maxEndDt = DateTime.fromFormat(maxPubEndDate, "yyyy-MM-dd")
        let maxEndDt = helper.dateFromString(maxPubEndDate)
        if(endDt > maxEndDt) {
          return `Publicity cannot end after ${maxEndDt.toFormat("MM/dd/yyyy")}`
        }
      }
      if(eventDates) {
        let dates = eventDates.split(",").map(d => DateTime.fromFormat(d.trim(), "yyyy-MM-dd")).sort()
        if(endDt > dates[dates.length - 1]) {
          return 'Publicity cannot end after event'
        }
      }
    }
    return true
  },
  childcareCloseIsValid: (value: string, eventDates: string) => {
    if(eventDates) {
      let dates = eventDates.split(",").map(d => DateTime.fromFormat(d.trim(), "yyyy-MM-dd")).sort()
      // let dt = DateTime.fromFormat(value, "yyyy-MM-dd")
      let dt = helper.dateFromString(value)
      let maxCloseDate
      if(dates.length > 1) {
        maxCloseDate = dates[0].minus({ week: 1 })
        if(dt > maxCloseDate) {
          return 'Childcare registration must close 1 week before recurring events.'
        }
      } else {
        maxCloseDate = dates[0].minus({ day: 2 })
        if(dt > maxCloseDate) {
          return 'Childcare registration must close 48 hours before one time events.'
        }
      }
    }
    return true
  },
  findTense(request: ContentChannelItemBag, ministries: DefinedValueBag[] | undefined, numDays: any, specificDate?: any): String {
    if (request.attributeValues) {
      let av = request?.attributeValues.EventDates
      if (av) {
        let dates = av?.split(",").map(d => d.trim())
        if (dates && dates.length > 0) {
          let today = DateTime.now()
          let first = dates.map((i) => {
            return helper.dateFromString(i) 
            //DateTime.fromFormat(i, 'yyyy-MM-dd')
          })?.sort().shift()?.minus({ days: numDays })
          if(specificDate) {
            first = helper.dateFromString(specificDate).minus({ days: numDays })
          }
          let isFuneralRequest = false
          let val = request.attributeValues.Ministry
          let ministry = {} as DefinedValueBag
          if(val != '' && ministries) {
            let min = JSON.parse(val) as ListItemBag
            ministry = ministries?.filter((dv: any) => {
              return dv.guid == min.value
            })[0]
          }
          if(ministry?.value?.toLowerCase().includes("funeral")) {
            isFuneralRequest = true
          }
          if (isFuneralRequest || (first && first.startOf("day") >= today.startOf("day"))) {
            return 'is'
          }
          return 'was'
        } 
      }
    }
    return 'is'
  },
  isSectionLocked(request: ContentChannelItemBag | undefined, days: number | null, date: DateTime | null) {
    let today = DateTime.now()
    // if(request?.attributeValues?.RequestStatus != "Draft" && request?.attributeValues?.RequestStatus != "Submitted" ) {
    //   today = helper.dateFromString(request?.startDateTime)
    // }
    let checkDate = date.minus({ days: days})
    return checkDate.startOf("day") < today.startOf("day")
  },
  validate(request: ContentChannelItemBag | undefined, events: ContentChannelItemBag[], locations: DefinedValueBag[] | undefined, ministries: DefinedValueBag[] | undefined, isSuperUser: boolean | undefined) {
    console.log('validate')
    let requestIsValid = true
    let invalidSections = [] as string[]
    let detailInvalidSections = [] as any[]
    let invalidCategories = [] as string[]
    let readonlySections = [] as string[]
    let detailReadonlySections = [] as any[]

    if(request && request.attributeValues) {
      let dates = request.attributeValues.EventDates.split(',').map((d) => DateTime.fromFormat(d.trim(), 'yyyy-MM-dd')).sort()
      let firstDate = dates[0]
      let lastDate = dates[dates.length - 1]
      events.forEach((e: any) => {
        if(e?.attributeValues) {
          if(e.attributeValues.EventDate) {
            let d = e.attributeValues.EventDate.trim()
            if(d.includes('T')) {
              d = d.split('T')[0]
            }
            e.date = DateTime.fromFormat(d, 'yyyy-MM-dd')
          } else {
            e.date = firstDate
          }
        }
      })
      console.log('Events with Date', events)

      if(this.required(request.title, '') != true ||
        this.required(request.attributeValues.Contact, '') != true ||
        this.required(request.attributeValues.Ministry, '') != true ||
        this.required(request.attributeValues.EventDates, '') != true
      ) {
        requestIsValid = false
      }

      let isFuneralRequest = false
      let val = request.attributeValues.Ministry
      let ministry = {} as DefinedValueBag
      if(val != '' && ministries) {
        let min = JSON.parse(val) as ListItemBag
        ministry = ministries?.filter((dv: any) => {
          return dv.guid == min.value
        })[0]
      }
      if(ministry?.value?.toLowerCase().includes("funeral")) {
        isFuneralRequest = true
      }

      if(!isFuneralRequest) {
        //Process Readonly Sections for Request
        let reqSections = helper.sectionInfo.filter(section => section.section == "Publicity" || section.section == "Calendar" || section.section == "Production" || section.section == "Worship")
        reqSections.forEach(section => {
          if(section.attr) {
            if(request.attributeValues[section.attr] == 'True') {
              let details = events as any
              if(section.occ_attr) {
                details = events.filter((e: any) => {
                  if(e?.attributeValues) {
                    return e.attributeValues[section.occ_attr] == 'True'
                  }
                }) as any
              } 
              let date = firstDate
              if(details?.length > 0) {
                date = details[0].date
              }
              if(section.section == "Calendar") {
                if(request?.attributeValues?.WebCalendarGoLive) {
                  date = helper.dateFromString(request?.attributeValues?.WebCalendarGoLive)
                }
              }
              let isLocked = this.isSectionLocked(request, section.days, date)
              console.log('is ' + section.section + ' Locked?')
              console.log(section, isLocked)
              if(isLocked) {
                readonlySections.push(section.section)
              }
            }
          }
        })
      }
      //Process Readonly Sections for Details
      events.forEach((e: any, idx: number) => {
        detailReadonlySections.push({ idx: idx, date: e?.attributeValues?.EventDate, readonlySections: [] })
        if(!isFuneralRequest) {
          helper.sectionInfo.forEach(section => {
            if(section.attr) {
              if(request.attributeValues[section.attr] == 'True') {
                let date = firstDate
                if(e.attributeValues.EventDate) {
                  date = helper.dateFromString(e.attributeValues.EventDate)
                }
                if(section.occ_attr) {
                  if(e.attributeValues[section.occ_attr] == 'True') {
                    //Service requested for this date, so process additional rules
                    if(section.section == "Registration" || section.section == "Childcare Registration") {
                      if(e.attributeValues.RegistrationStartDate) {
                        date = helper.dateFromString(e.attributeValues.RegistrationStartDate)
                      }
                    } 
                  }
                } 
                let isLocked = this.isSectionLocked(request, section.days, date)
                console.log('is ' + section.section + ' Locked?', isLocked)
                if(isLocked) {
                  detailReadonlySections[idx].readonlySections.push(section.section)
                }
              }
            }
          })
        }
      })

      //Drafts, cut anything that is past-deadline
      //Do this before validation so we don't have errors display for sections not on the request anymore
      if(request.attributeValues.RequestStatus == 'Draft') {
        helper.sectionInfo.forEach(section => {
          if(readonlySections.includes(section.section)) {
            if(section.attr) {
              request.attributeValues[section.attr] = 'False'
              let validSections = request.attributeValues?.RequestType.split(',') as string[]
              validSections = validSections.filter(s => {
                return s.trim() != section.section
              })
              request.attributeValues.RequestType = validSections.join(',')
            }
          }
        })
        events.forEach((e: any, idx: number) => {
          helper.sectionInfo.forEach(section => {
            if(detailReadonlySections[idx].readonlySections.includes(section.section)) {
              if(section.occ_attr) {
                e.attributeValues[section.occ_attr] = 'False'
              }
            }
          })
        })
      }

      //Process Invalid Sections for Request
      if(request.attributeValues.NeedsPublicity == 'True') {
        if(this.required(request.attributeValues?.WhyAttend, '') != true) {
          requestIsValid = false
          let idx = invalidSections.indexOf('Publicity')
          if(idx < 0) {
            invalidSections.push('Publicity')
          }
        }
      }
      if(request.attributeValues.NeedsWebCalendar == 'True') {
        if(this.required(request.attributeValues?.WebCalendarDescription, '') != true || 
          this.required(request.attributeValues?.WebCalendarGoLive, '') != true || 
          this.dateCannotBeAfterEvent(request.attributeValues?.WebCalendarGoLive, lastDate.toFormat("yyyy-MM-dd"), '') != true
        ) {
          requestIsValid = false
          let idx = invalidSections.indexOf('Calendar')
          if(idx < 0) {
            invalidSections.push('Calendar')
          }
        }
      }
      if(request.attributeValues.NeedsProductionAccommodations == 'True' && request.attributeValues.IsExecApproved == 'True') {
        if(this.required(request.attributeValues?.ProductionLightingNeeds, '') != true ||
          this.required(request.attributeValues?.ProductionMediaNeeds, '') != true ||
          this.required(request.attributeValues?.ProductionSetup, '') != true ||
          this.required(request.attributeValues?.PublicArrivalTime, '') != true
        ) {
          requestIsValid = false
          let idx = invalidSections.indexOf('Production')
          if(idx < 0) {
            invalidSections.push('Production')
          }
        }
      }
      if(request.attributeValues.NeedsWorship == 'True') {
        if(this.required(request.attributeValues?.NumberOfMusiciansDesired, '') != true ||
          this.required(request.attributeValues?.AmountBudgetedForMusicians, '') != true ||
          this.required(request.attributeValues?.WorshipLeaderRequest, '') != true ||
          this.required(request.attributeValues?.PublicArrivalTime, '') != true
        ) {
          requestIsValid = false
          let idx = invalidSections.indexOf('Worship')
          if(idx < 0) {
            invalidSections.push('Worship')
          }
        }
      }
      
      //Process Invalid Sections for Details
      if(events && events.length > 0) {
        for(let i=0; i < events.length; i++) {
          detailInvalidSections.push({idx: i, date: events[i]?.attributeValues?.EventDate, invalidSections: [] })
          let eventIsValid = true
          if(this.required(events[i].attributeValues?.StartTime, '') != true ||
            this.required(events[i].attributeValues?.EndTime, '') != true ||
            this.timeIsValid(events[i].attributeValues?.StartTime as string, events[i].attributeValues?.EndTime as string, true) != true 
          ) {
            requestIsValid = false
            eventIsValid = false
          }
          helper.sectionInfo.forEach(section => {
            if(section.attr) {
              if(request.attributeValues[section.attr] == 'True') {
                if(section.occ_attr) {
                  if(events[i].attributeValues[section.occ_attr] == 'True') {
                    if(section.section == 'Space') {
                      let attendance = events[i].attributeValues?.ExpectedAttendance as string
                      let numAttendance = parseInt(attendance)
                      let rooms = events[i].attributeValues?.Rooms as string
                      if(this.required(events[i].attributeValues?.Rooms, '') != true ||
                        this.required(events[i].attributeValues?.ExpectedAttendance, '') != true ||
                        ( locations && this.attendance(numAttendance, rooms, locations, '') != true ) || 
                        this.largeEventSecurity(numAttendance, request.attributeValues.NeedsOpsAccommodations, `${events[i].attributeValues?.NeedsSecurity}`, isSuperUser ) != true
                      ) {
                        requestIsValid = false
                        eventIsValid = false
                        detailInvalidSections[i].invalidSections.push(section.section)
                      }
                    } else if (section.section == 'Online') {
                      if(this.required(events[i].attributeValues?.EventURL, '') != true) {
                        requestIsValid = false
                        eventIsValid = false
                        detailInvalidSections[i].invalidSections.push(section.section)
                      }
                    } else if (section.section == 'Catering') {
                      let drinkTime = events[i].attributeValues?.DrinkTime as string
                      let foodTime = events[i].attributeValues?.FoodTime as string
                      let endTime = events[i].attributeValues?.EndTime as string
                      let drinks = events[i].attributeValues?.Drinks as string
                      if(this.required(events[i].attributeValues?.PreferredVendor, '') != true ||
                        this.required(events[i].attributeValues?.FoodBudgetLine, '') != true ||
                        this.required(events[i].attributeValues?.PreferredMenu, '') != true ||
                        this.required(events[i].attributeValues?.FoodTime, '') != true ||
                        this.timeCannotBeAfterEvent(foodTime, endTime, '') != true ||
                        this.drinkTimeRequired(drinkTime, drinks, '') != true ||
                        (events[i].attributeValues?.NeedsDelivery == 'True' && 
                          this.required(events[i].attributeValues?.FoodSetupLocation, '') != true) ||
                        (events[i].attributeValues?.NeedsDietaryAccommodations == 'True' && 
                          this.required(events[i].attributeValues?.DietaryAccommodationInfo, '') != true
                        ) 
                      ) {
                        requestIsValid = false
                        eventIsValid = false
                        detailInvalidSections[i].invalidSections.push(section.section)
                      }
                    } else if (section.section == 'Childcare') {
                      let ccStartTime = events[i].attributeValues?.ChildcareStartTime as string
                      let endTime = events[i].attributeValues?.EndTime as string
                      if(this.required(events[i].attributeValues?.ChildcareStartTime, '') != true ||
                        this.timeCannotBeAfterEvent(ccStartTime, endTime, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareEndTime, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareOptions, '') != true ||
                        this.required(events[i].attributeValues?.EstimatedNumberofKids, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareBudgetMinistry, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareBudgetLine, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareOptions, '') != true 
                      ) {
                        requestIsValid = false
                        eventIsValid = false
                        detailInvalidSections[i].invalidSections.push(section.section)
                      }
                    } else if (section.section == 'Childcare Registration') {
                      if(this.nonNegativeNumber(events[i].attributeValues?.ChildcareCost as string, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareRegistrationCloseDate, '') != true ||
                        this.childcareCloseIsValid(events[i].attributeValues?.ChildcareRegistrationCloseDate as string, request.attributeValues.EventDates) != true 
                      ) {
                        requestIsValid = false
                        eventIsValid = false
                        detailInvalidSections[i].invalidSections.push(section.section)
                      }
                    } else if (section.section == 'Childcare Catering') {
                      let ccFoodTime = events[i].attributeValues?.ChildcareFoodTime as string
                      let endTime = events[i].attributeValues?.EndTime as string
                      if(this.required(events[i].attributeValues?.ChildcareVendor, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareCateringBudgetMinistry, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareCateringBudgetLine, '') != true ||
                        this.required(events[i].attributeValues?.ChildcarePreferredMenu, '') != true ||
                        this.required(events[i].attributeValues?.ChildcareFoodTime, '') != true ||
                        this.timeCannotBeAfterEvent(ccFoodTime, endTime, '') != true
                      ) {
                        requestIsValid = false
                        eventIsValid = false
                        detailInvalidSections[i].invalidSections.push(section.section)
                      }
                    } else if (section.section == 'Registration') {
                      if(events[i].attributeValues?.EventNeedsSeparateLink == 'True') {
                        let regStartDate = events[i].attributeValues?.RegistrationStartDate as string
                        let regEndDate = events[i].attributeValues?.RegistrationEndDate as string
                        let lastDate = events[i].attributeValues?.EventDate as string
                        let maxReg = parseInt(events[i].attributeValues?.MaxRegistrants as string) 
                        if(lastDate == '') {
                          let dates = request.attributeValues.EventDates.split(",").map((d: string) => d.trim())
                          if(dates && dates.length > 0) {
                            lastDate == dates[dates.length - 1]
                          }
                        }
                        if(this.required(events[i].attributeValues?.RegistrationStartDate, '') != true ||
                          this.dateCannotBeAfterEvent(regStartDate, lastDate, '') != true ||
                          this.required(events[i].attributeValues?.RegistrationFeeType, '') != true ||
                          (events[i].attributeValues?.RegistrationFeeType.split(",").includes('Online Fee') && this.required(events[i].attributeValues?.OnlineRegistrationFee, '') != true) ||
                          (events[i].attributeValues?.RegistrationFeeType.split(",").includes('Fee per Individual') && this.required(events[i].attributeValues?.IndividualRegistrationFee, '') != true) ||
                          (events[i].attributeValues?.RegistrationFeeType.split(",").includes('Fee per Couple') && this.required(events[i].attributeValues?.CoupleRegistrationFee, '') != true) ||
                          (!events[i].attributeValues?.RegistrationFeeType.split(",").includes('No Fees') && this.required(events[i].attributeValues?.RegistrationFeeBudgetMinistry, '') != true) ||
                          (!events[i].attributeValues?.RegistrationFeeType.split(",").includes('No Fees') && this.required(events[i].attributeValues?.RegistrationFeeBudgetLine, '') != true) ||
                          this.required(events[i].attributeValues?.RegistrationEndDate, '') != true ||
                          this.dateCannotBeAfterEvent(regEndDate, lastDate, '') != true ||
                          this.required(events[i].attributeValues?.RegistrationEndTime, '') != true ||
                          this.required(events[i].attributeValues?.MaxRegistrants, '') != true ||
                          this.maxRegistration(maxReg, events[i].attributeValues?.Rooms, locations as any[], events[i].attributes?.MaxRegistrants.name, request.attributeValues.NeedsOnline == 'True') != true ||
                          this.required(events[i].attributeValues?.RegistrationConfirmationEmailSender, '') != true ||
                          (events[i].attributeValues?.NeedsCustomCommContent == 'True' && this.required(events[i].attributeValues?.RegistrationConfirmationEmailAdditionalDetails, '') != true) ||
                          (events[i].attributeValues?.NeedsCustomCommContent == 'True' && events[i].attributeValues?.NeedsReminderEmail == 'True' && this.required(events[i].attributeValues?.RegistrationReminderEmailAdditionalDetails, '') != true)
                        ) {
                          requestIsValid = false
                          eventIsValid = false
                          detailInvalidSections[i].invalidSections.push(section.section)
                        }
                      }
                    } else if (section.section == 'Check-in') {
                      if((events[i].attributeValues?.NeedsDatabaseSupportTeam == 'True' && this.required(events[i].attributeValues?.DatabaseSupportStartTime, '') != true) ||
                        (events[i].attributeValues?.NeedsDatabaseSupportTeam == 'True' && this.timeCannotBeAfterEvent(events[i].attributeValues?.DatabaseSupportStartTime as string, events[i].attributeValues?.StartTime as string, '') != true) ||
                        (events[i].attributeValues?.NeedsAttendanceOccurrence == 'True' && this.charLimit(events[i].attributeValues?.CheckinGroupName as string, 22, 'Check-in group names', true, '') != true) ||
                        (events[i].attributeValues?.NeedsAttendanceOccurrence == 'True' && this.nonASCII(events[i].attributeValues?.CheckinGroupName as string, 'Check-in group names', true, '') != true)
                      ) {
                        requestIsValid = false
                        eventIsValid = false
                        detailInvalidSections[i].invalidSections.push(section.section)
                      }
                    } else if (section.section == 'Ops') {
                      if(events[i].attributeValues?.NeedsSecurity == 'True') {
                        if(this.required(events[i].attributeValues?.SecurityBudgetMinistry, '') != true ||
                          this.required(events[i].attributeValues?.SecurityBudgetLine, '') != true ||
                          this.required(events[i].attributeValues?.SecurityStartTime, '') != true ||
                          this.required(events[i].attributeValues?.SecurityEndTime, '') != true ||
                          this.securityMinimumHours(`${events[i].attributeValues?.SecurityStartTime}`, `${events[i].attributeValues?.SecurityEndTime}`) != true
                        ) {
                          requestIsValid = false
                          eventIsValid = false
                          detailInvalidSections[i].invalidSections.push(section.section)
                        }
                      }
                    }
                  }
                }
              }
            }
          })

          let event = events[i]
          if(event.attributeValues) {
            event.attributeValues.EventIsValid = eventIsValid ? 'True' : 'False'
          }
        }
      }

      if (request.attributeValues.RequestStatus == 'Submitted' || request.attributeValues.RequestStatus == 'In Progress'){
        helper.sectionInfo.forEach(section => {
          if(request.attributeValues && section.attr && section.status) {
            if(invalidSections.includes(section.section) && readonlySections.includes(section.section) && request.attributeValues[section.status] != '1') {
              console.log('SSP Status for Invalid Section ' + section.section, request.attributeValues[section.status])
              request.attributeValues[section.attr] = 'False'
            }
          }
        })
        events.forEach((e: any, idx: number) => {
          helper.sectionInfo.forEach(section => {
            if(e.attributeValues && section.occ_attr && section.status && request.attributeValues) {
              if(detailInvalidSections[idx].invalidSections.includes(section.section) && detailReadonlySections[idx].readonlySections.includes(section.section) && request.attributeValues[section.status] != '1') {
                console.log('SSP Status for Invalid Section ' + section.section, request.attributeValues[section.status])
                e.attributeValues[section.attr] = 'False'
              }
            }
          })
        })
      }
      console.log('Readonly Sections')
      console.log(readonlySections)
      console.log(detailReadonlySections)
      console.log('Invalid Sections')
      console.log(invalidSections)
      console.log(detailInvalidSections)

      request.attributeValues.RequestIsValid = requestIsValid ? 'True' : 'False'
      return { isValid: requestIsValid, invalidSections: invalidSections, detailInvalidSections: detailInvalidSections, readonlySections: readonlySections, detailReadonlySections: detailReadonlySections }
    }
  },
  validateOG(request: ContentChannelItemBag | undefined, events: ContentChannelItemBag[], locations: DefinedValueBag[] | undefined, ministries: DefinedValueBag[] | undefined, isSuperUser: boolean | undefined) {
    let requestIsValid = true
    let invalidSections = [] as string[]
    let readonlySections = [] as string[]
    if(request && request.attributeValues) {
      let dates = request.attributeValues.EventDates.split(',').map((d) => DateTime.fromFormat(d.trim(), 'yyyy-MM-dd')).sort()
      let firstDate = dates[0]
      let lastDate = dates[dates.length - 1]

      if(this.required(request.title, '') != true ||
        this.required(request.attributeValues.Contact, '') != true ||
        this.required(request.attributeValues.Ministry, '') != true ||
        this.required(request.attributeValues.EventDates, '') != true
      ) {
        requestIsValid = false
      }

      let twoWeeksTense = this.findTense(request, ministries, 14)
      let thirtyDaysTense = this.findTense(request, ministries,30)
      let pubDateCutOff = lastDate.minus({weeks: 6})
      if(request.attributeValues.PublicityStartDate) {
        pubDateCutOff = DateTime.fromISO(request.attributeValues.PublicityStartDate).minus({days: 21})
      }
      let sixWeeksTense = DateTime.now() > pubDateCutOff ? 'was' : 'is'
      let registrationFirstGoLive = ''
      if(request.attributeValues.IsSame == 'True') {
        if(events && events.length > 0 ) {
          let event = events[0]
          registrationFirstGoLive = event?.attributeValues?.RegistrationStartDate as string
        }
      } else {
        let registrationDates = events.map((e: any) => { 
          return helper.dateFromString(e?.attributeValues?.RegistrationStartDate)
        }).filter((dt: any) => { 
          return dt !== null && dt !== undefined
        }).sort((a: any, b: any) => {
          if(a < b) {
            return -1
          } else if(a > b) {
            return 1
          }
          return 0
        })
        console.log('All Reg Dates', registrationDates)
        if(registrationDates && registrationDates.length > 0) {
          let regDate = registrationDates[0]
          registrationFirstGoLive = regDate?.toFormat('yyyy-MM-dd') as string
        }
      }
      console.log('REGISTRATION TENSE')
      console.log(registrationFirstGoLive)
      let registrationTense = this.findTense(request, ministries,14, registrationFirstGoLive)
      console.log(registrationTense)
      let webCalTense = this.findTense(request, ministries,14, request.attributeValues.WebCalendarGoLive)

      //Drafts, cut anything that is past-deadline
      //Do this before validation so we don't have errors display for sections not on the request anymore
      if(request.attributeValues.RequestStatus == 'Draft') {
        if(twoWeeksTense == 'was') {
          request.attributeValues.NeedsOnline = 'False'
          request.attributeValues.NeedsCatering = 'False'
          request.attributeValues.NeedsOpsAccommodations = 'False'
          request.attributeValues.NeedsWebCalendar = 'False'
          request.attributeValues.NeedsProductionAccommodations = 'False'
          request.attributeValues.NeedsRegistration = 'False'
          request.attributeValues.NeedsCheckin = 'False'
          request.attributeValues.NeedsWorship = 'False'
          let removeSections = helper.sectionInfo.filter(si => {
            return si.attr == 'NeedsOnline' || si.attr == 'NeedsCatering' || si.attr == 'NeedsOpsAccommodations' || si.attr == 'NeedsWebCalendar' || 
            si.attr == 'NeedsProductionAccommodations' || si.attr == 'NeedsRegistration' || si.attr == 'NeedsWorship' 
          }).map(si => si.type)
          let validSections = request.attributeValues.RequestType.split(',')
          validSections = validSections.filter(s => {
            return !removeSections.includes(s.trim())
          })
          request.attributeValues.RequestType = validSections.join(',')
        }
        if(thirtyDaysTense == 'was') {
          request.attributeValues.NeedsChildCare = 'False'
          let removeSections = helper.sectionInfo.filter(si => {
            return si.attr == 'NeedsChildCare' || si.attr == 'NeedsChildCareCatering'
          }).map(si => si.type)
          let validSections = request.attributeValues.RequestType.split(',')
          validSections = validSections.filter(s => {
            return !removeSections.includes(s.trim())
          })
          request.attributeValues.RequestType = validSections.join(',')
        }
        if(sixWeeksTense == 'was') {
          request.attributeValues.NeedsPublicity = 'False'
          let removeSections = helper.sectionInfo.filter(si => {
            return si.attr == 'NeedsPublicity'
          }).map(si => si.type)
          let validSections = request.attributeValues.RequestType.split(',')
          validSections = validSections.filter(s => {
            return !removeSections.includes(s.trim())
          })
          request.attributeValues.RequestType = validSections.join(',')
        }
      }

      //Fields on Event 
      let submittedDate = DateTime.now()
      if(request?.attributeValues?.RequestStatus != 'Draft') {
        if(request?.startDateTime) {
          submittedDate = DateTime.fromISO(request?.startDateTime)
        }
      }
      if(request.attributeValues.NeedsPublicity == 'True') {
        // let minStart = submittedDate.plus({weeks: 3})
        // let minPubStartDate = minStart.toFormat("yyyy-MM-dd")
        // let maxPubStartDate = firstDate.minus({weeks: 3}).toFormat("yyyy-MM-dd")
        if(this.required(request.attributeValues?.WhyAttend, '') != true) {
          requestIsValid = false
          let idx = invalidSections.indexOf('Publicity')
          if(idx < 0) {
            invalidSections.push('Publicity')
          }
        }
      }
      if(request.attributeValues.NeedsWebCalendar == 'True') {
        if(this.required(request.attributeValues?.WebCalendarDescription, '') != true || 
          this.required(request.attributeValues?.WebCalendarGoLive, '') != true || 
          this.dateCannotBeAfterEvent(request.attributeValues?.WebCalendarGoLive, lastDate.toFormat("yyyy-MM-dd"), '') != true
        ) {
          requestIsValid = false
          let idx = invalidSections.indexOf('Calendar')
          if(idx < 0) {
            invalidSections.push('Calendar')
          }
        }
      }
      if(request.attributeValues.NeedsProductionAccommodations == 'True' && request.attributeValues.IsExecApproved == 'True') {
        if(this.required(request.attributeValues?.ProductionLightingNeeds, '') != true ||
          this.required(request.attributeValues?.ProductionMediaNeeds, '') != true ||
          this.required(request.attributeValues?.ProductionSetup, '') != true ||
          this.required(request.attributeValues?.PublicArrivalTime, '') != true
        ) {
          requestIsValid = false
          let idx = invalidSections.indexOf('Production')
          if(idx < 0) {
            invalidSections.push('Production')
          }
        }
      }
      if(request.attributeValues.NeedsWorship == 'True') {
        if(this.required(request.attributeValues?.NumberOfMusiciansDesired, '') != true ||
          this.required(request.attributeValues?.AmountBudgetedForMusicians, '') != true ||
          this.required(request.attributeValues?.WorshipLeaderRequest, '') != true ||
          this.required(request.attributeValues?.PublicArrivalTime, '') != true
        ) {
          requestIsValid = false
          let idx = invalidSections.indexOf('Worship')
          if(idx < 0) {
            invalidSections.push('Worship')
          }
        }
      }

      //Fields on Event Details
      if(events && events.length > 0) {
        for(let i=0; i < events.length; i++) {
          let eventIsValid = true
          if(this.required(events[i].attributeValues?.StartTime, '') != true ||
            this.required(events[i].attributeValues?.EndTime, '') != true ||
            this.timeIsValid(events[i].attributeValues?.StartTime as string, events[i].attributeValues?.EndTime as string, true) != true 
          ) {
            requestIsValid = false
            eventIsValid = false
          }
          if(request.attributeValues.NeedsSpace == 'True') {
            let attendance = events[i].attributeValues?.ExpectedAttendance as string
            let numAttendance = parseInt(attendance)
            let rooms = events[i].attributeValues?.Rooms as string
            if(this.required(events[i].attributeValues?.Rooms, '') != true ||
              this.required(events[i].attributeValues?.ExpectedAttendance, '') != true ||
              ( locations && this.attendance(numAttendance, rooms, locations, '') != true ) || 
              this.largeEventSecurity(numAttendance, request.attributeValues.NeedsOpsAccommodations, `${events[i].attributeValues?.NeedsSecurity}`, isSuperUser ) != true
            ) {
              requestIsValid = false
              eventIsValid = false
              let idx = invalidSections.indexOf('Space')
              if(idx < 0) {
                invalidSections.push('Space')
              }
            }
          }
          if(request.attributeValues.NeedsOnline == 'True') {
            if(this.required(events[i].attributeValues?.EventURL, '') != true) {
              requestIsValid = false
              eventIsValid = false
              let idx = invalidSections.indexOf('Online')
              if(idx < 0) {
                invalidSections.push('Online')
              }
            }
          }
          if(request.attributeValues.NeedsCatering == 'True') {
            let drinkTime = events[i].attributeValues?.DrinkTime as string
            let foodTime = events[i].attributeValues?.FoodTime as string
            let endTime = events[i].attributeValues?.EndTime as string
            let drinks = events[i].attributeValues?.Drinks as string
            if(this.required(events[i].attributeValues?.PreferredVendor, '') != true ||
              this.required(events[i].attributeValues?.FoodBudgetLine, '') != true ||
              this.required(events[i].attributeValues?.PreferredMenu, '') != true ||
              this.required(events[i].attributeValues?.FoodTime, '') != true ||
              this.timeCannotBeAfterEvent(foodTime, endTime, '') != true ||
              this.drinkTimeRequired(drinkTime, drinks, '') != true ||
              (events[i].attributeValues?.NeedsDelivery == 'True' && 
                this.required(events[i].attributeValues?.FoodSetupLocation, '') != true) ||
              (events[i].attributeValues?.NeedsDietaryAccommodations == 'True' && 
                this.required(events[i].attributeValues?.DietaryAccommodationInfo, '') != true
              ) 
            ) {
              requestIsValid = false
              eventIsValid = false
              let idx = invalidSections.indexOf('Catering')
              if(idx < 0) {
                invalidSections.push('Catering')
              }
            }
          }
          if(request.attributeValues.NeedsChildCare == 'True') {
            let ccStartTime = events[i].attributeValues?.ChildcareStartTime as string
            let endTime = events[i].attributeValues?.EndTime as string
            if(this.required(events[i].attributeValues?.ChildcareStartTime, '') != true ||
              this.timeCannotBeAfterEvent(ccStartTime, endTime, '') != true ||
              this.required(events[i].attributeValues?.ChildcareEndTime, '') != true ||
              this.required(events[i].attributeValues?.ChildcareOptions, '') != true ||
              this.required(events[i].attributeValues?.EstimatedNumberofKids, '') != true ||
              this.required(events[i].attributeValues?.ChildcareBudgetMinistry, '') != true ||
              this.required(events[i].attributeValues?.ChildcareBudgetLine, '') != true ||
              this.required(events[i].attributeValues?.ChildcareOptions, '') != true 
            ) {
              requestIsValid = false
              eventIsValid = false
              let idx = invalidSections.indexOf('Childcare')
              if(idx < 0) {
                invalidSections.push('Childcare')
              }
            }
            if(this.nonNegativeNumber(events[i].attributeValues?.ChildcareCost as string, '') != true ||
              this.required(events[i].attributeValues?.ChildcareRegistrationCloseDate, '') != true ||
              this.childcareCloseIsValid(events[i].attributeValues?.ChildcareRegistrationCloseDate as string, request.attributeValues.EventDates) != true 
            ) {
              requestIsValid = false
              eventIsValid = false
              let idx = invalidSections.indexOf('Childcare Registration')
              if(idx < 0) {
                invalidSections.push('Childcare Registration')
              }
            }
          }
          if(request.attributeValues.NeedsChildCareCatering == 'True') {
            let ccFoodTime = events[i].attributeValues?.ChildcareFoodTime as string
            let endTime = events[i].attributeValues?.EndTime as string
            if(this.required(events[i].attributeValues?.ChildcareVendor, '') != true ||
              this.required(events[i].attributeValues?.ChildcareCateringBudgetMinistry, '') != true ||
              this.required(events[i].attributeValues?.ChildcareCateringBudgetLine, '') != true ||
              this.required(events[i].attributeValues?.ChildcarePreferredMenu, '') != true ||
              this.required(events[i].attributeValues?.ChildcareFoodTime, '') != true ||
              this.timeCannotBeAfterEvent(ccFoodTime, endTime, '') != true
            ) {
              requestIsValid = false
              eventIsValid = false
              let idx = invalidSections.indexOf('Childcare Catering')
              if(idx < 0) {
                invalidSections.push('Childcare Catering')
              }
            }
          }
          if(request.attributeValues.NeedsRegistration == 'True') {
            if(i == 0 || (i > 0 && events[i].attributeValues?.EventNeedsSeparateLink == 'True')) {
              let regStartDate = events[i].attributeValues?.RegistrationStartDate as string
              let regEndDate = events[i].attributeValues?.RegistrationEndDate as string
              let lastDate = events[i].attributeValues?.EventDate as string
              let maxReg = parseInt(events[i].attributeValues?.MaxRegistrants as string) 
              if(lastDate == '') {
                let dates = request.attributeValues.EventDates.split(",").map((d: string) => d.trim())
                if(dates && dates.length > 0) {
                  lastDate == dates[dates.length - 1]
                }
              }
              if(this.required(events[i].attributeValues?.RegistrationStartDate, '') != true ||
                this.dateCannotBeAfterEvent(regStartDate, lastDate, '') != true ||
                this.required(events[i].attributeValues?.RegistrationFeeType, '') != true ||
                (events[i].attributeValues?.RegistrationFeeType.split(",").includes('Online Fee') && this.required(events[i].attributeValues?.OnlineRegistrationFee, '') != true) ||
                (events[i].attributeValues?.RegistrationFeeType.split(",").includes('Fee per Individual') && this.required(events[i].attributeValues?.IndividualRegistrationFee, '') != true) ||
                (events[i].attributeValues?.RegistrationFeeType.split(",").includes('Fee per Couple') && this.required(events[i].attributeValues?.CoupleRegistrationFee, '') != true) ||
                (!events[i].attributeValues?.RegistrationFeeType.split(",").includes('No Fees') && this.required(events[i].attributeValues?.RegistrationFeeBudgetMinistry, '') != true) ||
                (!events[i].attributeValues?.RegistrationFeeType.split(",").includes('No Fees') && this.required(events[i].attributeValues?.RegistrationFeeBudgetLine, '') != true) ||
                this.required(events[i].attributeValues?.RegistrationEndDate, '') != true ||
                this.dateCannotBeAfterEvent(regEndDate, lastDate, '') != true ||
                this.required(events[i].attributeValues?.RegistrationEndTime, '') != true ||
                this.required(events[i].attributeValues?.MaxRegistrants, '') != true ||
                this.maxRegistration(maxReg, events[i].attributeValues?.Rooms, locations as any[], events[i].attributes?.MaxRegistrants.name, request.attributeValues.NeedsOnline == 'True') != true ||
                this.required(events[i].attributeValues?.RegistrationConfirmationEmailSender, '') != true ||
                (events[i].attributeValues?.NeedsCustomCommContent == 'True' && this.required(events[i].attributeValues?.RegistrationConfirmationEmailAdditionalDetails, '') != true) ||
                (events[i].attributeValues?.NeedsCustomCommContent == 'True' && events[i].attributeValues?.NeedsReminderEmail == 'True' && this.required(events[i].attributeValues?.RegistrationReminderEmailAdditionalDetails, '') != true)
              ) {
                requestIsValid = false
                eventIsValid = false
                let idx = invalidSections.indexOf('Registration')
                if(idx < 0) {
                  invalidSections.push('Registration')
                }
              }
            }
            if((events[i].attributeValues?.NeedsDatabaseSupportTeam == 'True' && this.required(events[i].attributeValues?.DatabaseSupportStartTime, '') != true) ||
              (events[i].attributeValues?.NeedsDatabaseSupportTeam == 'True' && this.timeCannotBeAfterEvent(events[i].attributeValues?.DatabaseSupportStartTime as string, events[i].attributeValues?.StartTime as string, '') != true) ||
              (events[i].attributeValues?.NeedsAttendanceOccurrence == 'True' && this.charLimit(events[i].attributeValues?.CheckinGroupName as string, 22, 'Check-in group names', true, '') != true) ||
              (events[i].attributeValues?.NeedsAttendanceOccurrence == 'True' && this.nonASCII(events[i].attributeValues?.CheckinGroupName as string, 'Check-in group names', true, '') != true)
            ) {
              requestIsValid = false
              eventIsValid = false
              let idx = invalidSections.indexOf('Registration')
              if(idx < 0) {
                invalidSections.push('Registration')
              }
            }
          }
          let opsAttrs = [] as string[]
          let attrs = events[i].attributes
          for(let attr in attrs) {
            let categories = attrs[attr].categories as any[]
            if(categories.map((c: any) => c.name).includes('Event Ops Requests')) {
              opsAttrs.push(attr)
            }
          }
          let opsIsValid = false
          for(let attr in opsAttrs) {
            let event = events[i]
            if(event.attributeValues && (event.attributeValues[attr] != '' && event.attributeValues[attr] != 'False')) {
              opsIsValid = true
            }
          }
          if(request.attributeValues.NeedsOpsAccommodations == 'True') {
            if(events[i].attributeValues?.NeedsSecurity == 'True') {
              if(this.required(events[i].attributeValues?.SecurityBudgetMinistry, '') != true ||
                this.required(events[i].attributeValues?.SecurityBudgetLine, '') != true ||
                this.required(events[i].attributeValues?.SecurityStartTime, '') != true ||
                this.required(events[i].attributeValues?.SecurityEndTime, '') != true ||
                this.securityMinimumHours(`${events[i].attributeValues?.SecurityStartTime}`, `${events[i].attributeValues?.SecurityEndTime}`) != true
              ) {
                opsIsValid = false
              }
            }
          }

          if(!opsIsValid) {
            requestIsValid = false
            eventIsValid = false
            let idx = invalidSections.indexOf('Ops')
            if(idx < 0) {
              invalidSections.push('Ops')
            }
          }

          let event = events[i]
          if(event.attributeValues) {
            event.attributeValues.EventIsValid = eventIsValid ? 'True' : 'False'
          }
        }
      }

      //Remove/Readonly Sections
      if (request.attributeValues.RequestStatus == 'Submitted' || request.attributeValues.RequestStatus == 'In Progress'){
        //If the request is Submitted or In Progress, only remove if the section is invalid
        if(twoWeeksTense == 'was') {
          if(invalidSections.includes('Online')) {
            request.attributeValues.NeedsOnline = 'False'
          }
          if(invalidSections.includes('Catering')) {
            request.attributeValues.NeedsCatering = 'False'
          }
          if(invalidSections.includes('Childcare Catering')) {
            request.attributeValues.NeedsChildCareCatering = 'False'
          }
          if(invalidSections.includes('Ops')) {
            request.attributeValues.NeedsOpsAccommodations = 'False'
          }
          if(invalidSections.includes('Check-in')) {
            request.attributeValues.NeedsCheckin = 'False'
          }
          if(invalidSections.includes('Production')) {
            request.attributeValues.NeedsProductionAccommodations = 'False'
          }
          if(invalidSections.includes('Worship')) {
            request.attributeValues.NeedsWorship = 'False'
          }
        }
        if(registrationTense == 'was') {
          if(invalidSections.includes('Registration')) {
            request.attributeValues.NeedsRegistration = 'False'
          }
        }
        if(webCalTense == 'was') {
          if(invalidSections.includes('Calendar')) {
            request.attributeValues.NeedsWebCalendar = 'False'
          }
        }
        if(thirtyDaysTense == 'was' && invalidSections.includes('Childcare')) {
          request.attributeValues.NeedsChildCare = 'False'
        }
        if(sixWeeksTense == 'was' && invalidSections.includes('Publicity')) {
          request.attributeValues.NeedsPublicity = 'False'
        }
      } else {
        if(twoWeeksTense == 'was') {
          readonlySections.push('Online')
          readonlySections.push('Catering')
          readonlySections.push('Childcare Catering')
          readonlySections.push('Childcare Registration')
          readonlySections.push('Ops')
          readonlySections.push('Check-in')
          readonlySections.push('Production')
          readonlySections.push('Worship')
        }
        if(registrationTense == 'was') {
          readonlySections.push('Registration')
        }
        if(webCalTense == 'was') {
          readonlySections.push('Calendar')
        }
        if(thirtyDaysTense == 'was') {
          readonlySections.push('Childcare')
        }
        if(sixWeeksTense == 'was') {
          readonlySections.push('Publicity')
        }
      }
      console.log('Invalid Sections')
      console.log(invalidSections)
      console.log('ReadOnly Sections')
      console.log(readonlySections)
      
      let invalidCategories = [] as string[]
      let readOnlyCategories = [] as string[]
      if(invalidSections.length > 0) {
        invalidCategories = helper.sectionInfo.filter((si: any) => {
          return invalidSections.includes(si.section)
        }).map(si => si.section)
      }
      if(readOnlyCategories.length > 0) {
        readOnlyCategories = helper.sectionInfo.filter((si: any) => {
          return readOnlyCategories.includes(si.section)
        }).map(si => si.section)
      }

      request.attributeValues.RequestIsValid = requestIsValid ? 'True' : 'False'
      return { isValid: requestIsValid, invalidSections: invalidCategories, readonlySections: readonlySections }
    }
  }
}
export default rules