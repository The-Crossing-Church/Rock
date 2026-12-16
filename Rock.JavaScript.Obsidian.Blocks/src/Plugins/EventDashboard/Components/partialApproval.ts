import { defineComponent } from "vue"
import RockField from "@Obsidian/Controls/rockField.obs"
import RockLabel from "@Obsidian/Controls/rockLabel.obs"
import RockButton from "@Obsidian/Controls/rockButton.obs"
import RockHtml from "@Obsidian/Controls/htmlEditor.obs"
import PAValues from "./partialApprovalValues"


export default defineComponent({
    name: "EventDashboard.Components.Modal.PartialApproval",
    components: {
      "rck-field": RockField,
      "rck-lbl": RockLabel,
      "rck-btn": RockButton,
      "rck-html": RockHtml,
      "tcc-pa-val": PAValues,
    },
    props: {
      request: Object,
      rooms: Array,
      inventory: Array
    },
    setup() {

    },
    data() {
      return {
        approvedAttributes: [] as string[],
        deniedAttributes: [] as string[],
        eventChanges: [] as any[],
        titleApproved: null,
        message: ""
      };
    },
    computed: {
      productionTechChanges() {
        let attrs = [] as any[]
        if(this.request?.attributes && this.request?.attributeValues && this.request?.changes?.attributeValues) {
          for(let key in this.request.attributes) {
            let attr = this.request.attributes[key]
            let item = { attr: attr, value: "", changeValue: null }
            let categories = attr.categories.map((c: any) => c.name)
            if(categories.includes("Event Production")) {
              item.value = this.request.attributeValues[key]
              if(this.request.changes && this.request.changes?.attributeValues[key] != this.request.attributeValues[key]) {
                item.changeValue = this.request.changes.attributeValues[key]
              }
              if(item.changeValue != null && item.value != item.changeValue) {
                attrs.push(item)
              }
            }
          }
        }
        return attrs
      },
      worshipChanges() {
        let attrs = [] as any[]
        if(this.request?.attributes && this.request?.attributeValues && this.request?.changes?.attributeValues) {
          for(let key in this.request.attributes) {
            let attr = this.request.attributes[key]
            let item = { attr: attr, value: "", changeValue: null }
            let categories = attr.categories.map((c: any) => c.name)
            if(categories.includes("Event Worship")) {
              item.value = this.request.attributeValues[key]
              if(this.request.changes && this.request.changes?.attributeValues[key] != this.request.attributeValues[key]) {
                item.changeValue = this.request.changes.attributeValues[key]
              }
              if(item.changeValue != null && item.value != item.changeValue) {
                attrs.push(item)
              }
            }
          }
        }
        return attrs
      },
      publicityChanges() {
        let attrs = [] as any[]
        if(this.request?.attributes && this.request?.attributeValues && this.request?.changes?.attributeValues) {
          for(let key in this.request.attributes) {
            let attr = this.request.attributes[key]
            let item = { attr: attr, value: "", changeValue: null }
            let categories = attr.categories.map((c: any) => c.name)
            if(categories.includes("Event Publicity")) {
              item.value = this.request.attributeValues[key]
              if(this.request.changes && this.request.changes.attributeValues[key] != this.request.attributeValues[key]) {
                item.changeValue = this.request.changes.attributeValues[key]
              }
              if(item.changeValue != null && item.value != item.changeValue) {
                attrs.push(item)
              }
            }
          }
        }
        return attrs
      },
    },
    methods: {
      eventChangesConfig() {
        let events = [] as any[]
        if(this.request?.childItems) {
          for(let i=0; i<this.request.childItems.length; i++) {
            let item = {"eventIdKey": this.request.childItems[i].idKey, "date": this.request.childItems[i].attributeValues.EventDate, "approvedAttrs": [] as string[], "deniedAttrs": [] as string[], sections: [] as any[]}
            for(let key in this.request.childItems[i].attributes) {
              let attrItem = { attr: this.request.childItems[i].attributes[key], value: "", changeValue: null }
              if(attrItem.attr.categories.length == 0) {
                continue
              }
              let categories = attrItem.attr.categories.map((c: any) => c.name)
              attrItem.value = this.request.childItems[i].attributeValues[key]
              if(this.request.childItems[i].changes && this.request.childItems[i].changes.attributeValues[key] != this.request.childItems[i].attributeValues[key]) {
                attrItem.changeValue = this.request.childItems[i].changes.attributeValues[key]
              }
              if(key == 'AdditionalSetupImages') {
                let matrix = JSON.parse(attrItem.value)
                let items = []
                let chgMatrix = JSON.parse(attrItem.changeValue ? attrItem.changeValue : "{}")
                let chgItems = []
                if(matrix.matrixItems) {
                  items = matrix.matrixItems.map(mi => mi.editValues.Image)
                }
                if(chgMatrix.matrixItems) {
                  chgItems = chgMatrix.matrixItems.map(mi => mi.editValues.Image)
                }
                if(JSON.stringify(items) == JSON.stringify(chgItems)) {
                  attrItem.changeValue = null
                }
              }
              if(attrItem.changeValue != null && attrItem.value != attrItem.changeValue) {
                let existing = item.sections.map((s: any) => { return s.category }).indexOf(categories[0])
                if(existing >= 0) {
                  item.sections[existing].items.push(attrItem)
                } else {
                  item.sections.push({"category": categories[0], items: [attrItem]})
                }
              }
            }
            if(item.sections.length > 0) {
              events.push(item)
            }
          }
        }
        this.eventChanges = events
      },
      approveAttribute(idKey: string, key: string) {
        for(let i = 0; i < this.eventChanges.length; i++) {
          if(this.eventChanges[i].eventIdKey == idKey) {
            let idx = this.eventChanges[i].approvedAttrs.indexOf(key)
            if(idx < 0) {
              this.eventChanges[i].approvedAttrs.push(key)
            }
            idx = this.eventChanges[i].deniedAttrs.indexOf(key)
            if(idx >= 0) {
              this.eventChanges[i].deniedAttrs.splice(idx, 1)
            }
          }
        }
      },
      denyAttribute(idKey: string, key: string) {
        for(let i = 0; i < this.eventChanges.length; i++) {
          if(this.eventChanges[i].eventIdKey == idKey) {
            let idx = this.eventChanges[i].approvedAttrs.indexOf(key)
            if(idx >= 0) {
              this.eventChanges[i].approvedAttrs.splice(idx, 1)
            }
            idx = this.eventChanges[i].deniedAttrs.indexOf(key)
            if(idx < 0) {
              this.eventChanges[i].deniedAttrs.push(key)
            }
          }
        }
      },
      approveRequestAttribute(key: string) {
        let idx = this.approvedAttributes.indexOf(key)
        if(idx < 0) {
          this.approvedAttributes.push(key)
        }
        idx = this.deniedAttributes.indexOf(key)
        if(idx >= 0) {
          this.deniedAttributes.splice(idx, 1)
        }
      },
      denyRequestAttribute(key: string) {
        let idx = this.approvedAttributes.indexOf(key)
        if(idx >= 0) {
          this.approvedAttributes.splice(idx, 1)
        }
        idx = this.deniedAttributes.indexOf(key)
        if(idx < 0) {
          this.deniedAttributes.push(key)
        }
      },
    },
    watch: {
      
    },
    mounted() {
      if(this.request) {
        this.eventChangesConfig()
      }
    },
    template: `
<div>
  <div class="row mb-2">
    <div class="col col-xs-12">
      <h4>Partial Approval for: {{request.title}}</h4>
    </div>
  </div>
  
  <template v-if="request.changes && request.title != request.changes.title">
    <div class="row" style="display: flex; align-items: center;">
      <div class="col col-xs-10">
        <div class="form-group static-control">
          <div class="row">
            <div class="col col-xs-6 text-red">
              <rck-lbl>Request Title</rck-lbl><br/>
              <template v-if="titleApproved">
                <div class="text-strikethrough">{{request.title}}</div>
              </template>
              <template v-else>
                {{request.title}}
              </template>
            </div>
            <div class="col col-xs-6 text-primary">
              <div style="padding-top: 18px;">
                <template v-if="!titleApproved">
                  <div class="text-strikethrough">
                    {{request.changes.title}}
                  </div>
                </template>
                <template v-else>
                  {{request.changes.title}}
                </template>
              </div>
            </div>
          </div>
        </div>
      </div>
      <div class="col col-xs-2">
        <rck-btn btnType="accent" class="mr-1 btn-circle" @click="titleApproved = true; approveRequestAttribute('Title')" :disabled="titleApproved == true">
          <i class="fa fa-check"></i>
        </rck-btn>
        <rck-btn btnType="red" class="btn-circle" @click="titleApproved = false; denyRequestAttribute('Title')" :disabled="titleApproved == false">
          <i class="fa fa-times"></i>
        </rck-btn>
      </div>
    </div>
  </template>
  <template v-if="request.attributeValues.Ministry != request.changes.attributeValues.Ministry">
    <tcc-pa-val 
      :attribute="request.attributes.Ministry"
      :originalValue="request.attributeValues.Ministry"
      :newValue="request.changes.attributeValues.Ministry"
      v-on:approved="approveRequestAttribute(request.attributes.Ministry.key)"
      v-on:denied="denyRequestAttribute(request.attributes.Ministry.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.Contact != request.changes.attributeValues.Contact">
    <tcc-pa-val 
      :attribute="request.attributes.Contact"
      :originalValue="request.attributeValues.Contact"
      :newValue="request.changes.attributeValues.Contact"
      v-on:approved="approveRequestAttribute(request.attributes.Contact.key)"
      v-on:denied="denyRequestAttribute(request.attributes.Contact.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.EventDates != request.changes.attributeValues.EventDates">
    <tcc-pa-val 
      :attribute="request.attributes.EventDates"
      :originalValue="request.attributeValues.EventDates"
      :newValue="request.changes.attributeValues.EventDates"
      v-on:approved="approveRequestAttribute(request.attributes.EventDates.key)"
      v-on:denied="denyRequestAttribute(request.attributes.EventDates.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsSpace != request.changes.attributeValues.NeedsSpace">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsSpace"
      :originalValue="request.attributeValues.NeedsSpace"
      :newValue="request.changes.attributeValues.NeedsSpace"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsSpace.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsSpace.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsCatering != request.changes.attributeValues.NeedsCatering">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsCatering"
      :originalValue="request.attributeValues.NeedsCatering"
      :newValue="request.changes.attributeValues.NeedsCatering"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsCatering.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsCatering.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsOpsAccommodations != request.changes.attributeValues.NeedsOpsAccommodations">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsOpsAccommodations"
      :originalValue="request.attributeValues.NeedsOpsAccommodations"
      :newValue="request.changes.attributeValues.NeedsOpsAccommodations"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsOpsAccommodations.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsOpsAccommodations.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsChildCare != request.changes.attributeValues.NeedsChildCare">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsChildCare"
      :originalValue="request.attributeValues.NeedsChildCare"
      :newValue="request.changes.attributeValues.NeedsChildCare"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsChildCare.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsChildCare.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsChildCareCatering != request.changes.attributeValues.NeedsChildCareCatering">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsChildCareCatering"
      :originalValue="request.attributeValues.NeedsChildCareCatering"
      :newValue="request.changes.attributeValues.NeedsChildCareCatering"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsChildCareCatering.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsChildCareCatering.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsRegistration != request.changes.attributeValues.NeedsRegistration">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsRegistration"
      :originalValue="request.attributeValues.NeedsRegistration"
      :newValue="request.changes.attributeValues.NeedsRegistration"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsRegistration.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsRegistration.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsCheckin != request.changes.attributeValues.NeedsCheckin">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsCheckin"
      :originalValue="request.attributeValues.NeedsCheckin"
      :newValue="request.changes.attributeValues.NeedsCheckin"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsCheckin.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsCheckin.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsWebCalendar != request.changes.attributeValues.NeedsWebCalendar">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsWebCalendar"
      :originalValue="request.attributeValues.NeedsWebCalendar"
      :newValue="request.changes.attributeValues.NeedsWebCalendar"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsWebCalendar.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsWebCalendar.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsPublicity != request.changes.attributeValues.NeedsPublicity">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsPublicity"
      :originalValue="request.attributeValues.NeedsPublicity"
      :newValue="request.changes.attributeValues.NeedsPublicity"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsPublicity.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsPublicity.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsProductionAccommodations != request.changes.attributeValues.NeedsProductionAccommodations">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsProductionAccommodations"
      :originalValue="request.attributeValues.NeedsProductionAccommodations"
      :newValue="request.changes.attributeValues.NeedsProductionAccommodations"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsProductionAccommodations.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsProductionAccommodations.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsWorship != request.changes.attributeValues.NeedsWorship">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsWorship"
      :originalValue="request.attributeValues.NeedsWorship"
      :newValue="request.changes.attributeValues.NeedsWorship"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsWorship.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsWorship.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.NeedsOnline != request.changes.attributeValues.NeedsOnline">
    <tcc-pa-val 
      :attribute="request.attributes.NeedsOnline"
      :originalValue="request.attributeValues.NeedsOnline"
      :newValue="request.changes.attributeValues.NeedsOnline"
      v-on:approved="approveRequestAttribute(request.attributes.NeedsOnline.key)"
      v-on:denied="denyRequestAttribute(request.attributes.NeedsOnline.key)"
    ></tcc-pa-val>
  </template>
  <template v-for="e in eventChanges" :key="e.eventIdKey">
    <h4>
      <template v-if="e.date != ''">Changes on {{e.date}}</template>
      <template v-else>Event Changes</template>
    </h4>
    <hr/>
    <template v-for="s in e.sections" :key="s.category">
      <h4 class="text-accent">{{s.category}}</h4>
      <tcc-pa-val 
        v-for="(i, idx) in s.items"
        :key="idx"
        :attribute="i.attr"
        :originalValue="i.value"
        :newValue="i.changeValue"
        :rooms="rooms"
        :inventory="inventory"
        v-on:approved="approveAttribute(e.eventIdKey, i.attr.key)"
        v-on:denied="denyAttribute(e.eventIdKey, i.attr.key)"
      ></tcc-pa-val>
    </template>
  </template>
  <h4 v-if="(publicityChanges.length > 0) || (productionTechChanges.length > 0) || (worshipChanges.length > 0) || (request.attributeValues.WebCalendarDescription != request.changes.attributeValues.WebCalendarDescription) || (request.attributeValues.Notes != request.changes.attributeValues.Notes)">Additional Changes</h4>
  <template v-if="publicityChanges.length > 0">
    <h4 class="text-accent">Publicity</h4>
    <tcc-pa-val 
      v-for="(i, idx) in publicityChanges"
      :key="idx"
      :attribute="i.attr"
      :originalValue="i.value"
      :newValue="i.changeValue"
      v-on:approved="approveRequestAttribute(i.attr.key)"
      v-on:denied="denyRequestAttribute(i.attr.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.WebCalendarDescription != request.changes.attributeValues.WebCalendarDescription">
    <h4 class="text-accent">Web Calendar</h4>
    <tcc-pa-val 
      :attribute="request.attributes.WebCalendarDescription"
      :originalValue="request.attributeValues.WebCalendarDescription"
      :newValue="request.changes.attributeValues.WebCalendarDescription"
      v-on:approved="approveRequestAttribute(request.attributes.WebCalendarDescription.key)"
      v-on:denied="denyRequestAttribute(request.attributes.WebCalendarDescription.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="productionTechChanges.length > 0">
    <h4 class="text-accent">Production Accommodations</h4>
    <tcc-pa-val 
      v-for="(i, idx) in productionTechChanges"
      :key="idx"
      :attribute="i.attr"
      :originalValue="i.value"
      :newValue="i.changeValue"
      v-on:approved="approveRequestAttribute(i.attr.key)"
      v-on:denied="denyRequestAttribute(i.attr.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="worshipChanges.length > 0">
    <h4 class="text-accent">Worship</h4>
    <tcc-pa-val 
      v-for="(i, idx) in worshipChanges"
      :key="idx"
      :attribute="i.attr"
      :originalValue="i.value"
      :newValue="i.changeValue"
      v-on:approved="approveRequestAttribute(i.attr.key)"
      v-on:denied="denyRequestAttribute(i.attr.key)"
    ></tcc-pa-val>
  </template>
  <template v-if="request.attributeValues.Notes != request.changes.attributeValues.Notes">
    <h4 class="text-accent">Notes</h4>
    <tcc-pa-val 
      :attribute="request.attributes.Notes"
      :originalValue="request.attributeValues.Notes"
      :newValue="request.changes.attributeValues.Notes"
      v-on:approved="approveRequestAttribute(request.attributes.Notes.key)"
      v-on:denied="denyRequestAttribute(request.attributes.Notes.key)"
    ></tcc-pa-val>
  </template>
  <h4>Custom Message</h4>
  <rck-html
    v-model="message"
    :editorHeight="300"
  ></rck-html>
</div>

<v-style>
  .text-red:empty::before {
    content: "Empty";
  }
  .form-control-static div {
    word-break: break-word;
    white-space: pre-wrap;
  }
</v-style>
`
});
